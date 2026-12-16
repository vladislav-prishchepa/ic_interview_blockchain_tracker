using System.Diagnostics;
using IC.Interview.BlockchainTracker.Service.Models;
using IC.Interview.BlockchainTracker.Service.Observability;
using System.Threading.Channels;
using System.Threading.Tasks.Dataflow;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public sealed class ChainTracker
{
    private readonly ChainId _chainId;
    private readonly BlockchainType _blockchainType;
    private readonly IBlockCypherRateLimiter _rateLimiter;
    private readonly IServiceScopeFactory _serviceScopeFactory;
    private readonly IApplicationMetrics _applicationMetrics;
    private readonly ITargetBlock<BlockchainSnapshotToPersist> _snapshotTargetBlock;
    private readonly TimeProvider _timeProvider;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly ILogger<ChainTracker> _logger;

    private readonly Channel<WorkItem> _queue = Channel.CreateBounded<WorkItem>(new BoundedChannelOptions(100)
    {
        SingleReader = true,
    });

    public ChainTracker(
        BlockchainType blockchainType,
        ChainId chainId,
        IBlockCypherRateLimiter rateLimiter,
        IServiceScopeFactory serviceScopeFactory,
        IApplicationMetrics applicationMetrics,
        ITargetBlock<BlockchainSnapshotToPersist> snapshotTargetBlock,
        TimeProvider timeProvider,
        IHostApplicationLifetime applicationLifetime,
        ILogger<ChainTracker> logger)
    {
        _blockchainType = blockchainType;
        _rateLimiter = rateLimiter;
        _serviceScopeFactory = serviceScopeFactory;
        _applicationMetrics = applicationMetrics;
        _snapshotTargetBlock = snapshotTargetBlock;
        _timeProvider = timeProvider;
        _applicationLifetime = applicationLifetime;
        _logger = logger;
        _chainId = chainId;
    }

    public void TriggerSnapshotFetch(TaskCompletionSource<TrackNowResult>? snapshotReceiver)
    {
        var workItem = new WorkItem
        {
            EnqueuedAtTimestamp = _timeProvider.GetTimestamp(),
            SnapshotReceiver = snapshotReceiver
        };

        if (!_queue.Writer.TryWrite(workItem))
        {
            if (snapshotReceiver is not null)
            {
                snapshotReceiver.TrySetResult(TrackNowError.Busy);
            }
        }
    }

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Blockchain {BlockchainType} {ChainId} tracker started", _blockchainType, _chainId.Value);
        try
        {
            while (await _queue.Reader.WaitToReadAsync(cancellationToken))
            {
                List<TaskCompletionSource<TrackNowResult>>? snapshotReceivers = null;
                while (_queue.Reader.TryRead(out var workItem))
                {
                    if (workItem.SnapshotReceiver is not null)
                    {
                        snapshotReceivers ??= new();
                        snapshotReceivers.Add(workItem.SnapshotReceiver);
                    }

                    _applicationMetrics.OnBlockchainTrackerWorkItemDequeued(
                        _blockchainType,
                        _chainId,
                        _timeProvider.GetElapsedTime(workItem.EnqueuedAtTimestamp));
                }

                using var activity = ApplicationTracing.ActivitySource.StartActivity(ActivityKind.Consumer, tags: [
                    new("blockchain_type", _blockchainType.ToString()),
                    new("chain_id", _chainId.Value)
                ]);
                try
                {
                    await _rateLimiter.WaitForNextCallAsync(cancellationToken);

                    var snapshotRequestedAt = _timeProvider.GetUtcNow().UtcDateTime;

                    using var serviceScope = _serviceScopeFactory.CreateScope();
                    var client = serviceScope.ServiceProvider.GetRequiredService<IBlockCypherClient>();
                    var result = await BuildSnapshotAsync(
                        _blockchainType,
                        _chainId,
                        snapshotRequestedAt,
                        client,
                        cancellationToken);

                    switch (result)
                    {
                        case BlockchainStateSnapshot snapshot:
                            _applicationMetrics.OnBlockCypherApiCallSucceeded(_blockchainType, _chainId);
                            activity?.SetStatus(ActivityStatusCode.Ok);
                            Debug.Assert(snapshot.BlockchainType == _blockchainType);
                            Debug.Assert(snapshot.ChainId == _chainId);
                            Debug.Assert(snapshot.RequestedAt == snapshotRequestedAt);

                            if (await _snapshotTargetBlock.SendAsync(
                                    new()
                                    {
                                        Snapshot = snapshot,
                                        BuildAtTimestamp = _timeProvider.GetTimestamp(),
                                        Callers = snapshotReceivers
                                    },
                                    cancellationToken))
                            {
                                // do not offer snapshot to waiting calls until it will be stored in DB
                                continue;
                            }

                            if (snapshotReceivers is not null)
                            {
                                foreach (var tcs in snapshotReceivers)
                                    tcs.TrySetResult(TrackNowError.Busy);
                            }

                            break;
                        case BlockCypherCallError error:
                            _applicationMetrics.OnBlockCypherApiCallFailed(_blockchainType, _chainId, error.Kind);
                            activity?.SetStatus(ActivityStatusCode.Error);

                            // in theory, BlockCypherCallErrorKind.ServerError could be retried, but
                            // BlockCypher's rate limiter behavior during 5xx is unknown, potentially
                            // it could waste the request budget which is very small already,
                            // so make no retries for now

                            // also there's no circuit breaker as we call API only a few times per hour

                            if (snapshotReceivers is not null)
                            {
                                foreach (var tcs in snapshotReceivers)
                                    tcs.TrySetResult(TrackNowError.BlockCypherCallError);
                            }

                            break;
                    }
                }
                catch (Exception exception)
                {
                    activity?.SetStatus(ActivityStatusCode.Error);
                    if (snapshotReceivers is not null)
                    {
                        foreach (var tcs in snapshotReceivers)
                            tcs.TrySetException(exception);
                    }

                    throw;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogCritical(exception, "Unexpected error occurred in chain tracker");
            _applicationLifetime.StopApplication();
        }
        finally
        {
            _queue.Writer.Complete();
            List<TaskCompletionSource<TrackNowResult>>? snapshotReceivers = null;
            while (_queue.Reader.TryRead(out var workItem))
            {
                if (workItem.SnapshotReceiver is not null)
                {
                    snapshotReceivers ??= new();
                    snapshotReceivers.Add(workItem.SnapshotReceiver);
                }
            }

            if (snapshotReceivers is not null)
            {
                foreach (var tcs in snapshotReceivers)
                    tcs.TrySetResult(TrackNowError.Busy);
            }
        }
    }

    private static async Task<BuildSnapshotResult> BuildSnapshotAsync(
        BlockchainType blockchainType,
        ChainId chainId,
        DateTime requestedAt,
        IBlockCypherClient client,
        CancellationToken cancellationToken)
    {
        return blockchainType switch
        {
            BlockchainType.Bitcoin => await client.GetBitcoinBlockchainInfoAsync(chainId, cancellationToken) switch
            {
                BlockCypherBitcoinBlockchainResponse dto => new BlockchainStateSnapshot<BlockCypherBitcoinBlockchainResponse>
                {
                    BlockchainType = blockchainType,
                    ChainId = chainId,
                    RequestedAt = requestedAt,
                    BlockHash = dto.Hash,
                    BlockHeight = dto.Height,
                    RawResponse = dto
                },
                BlockCypherCallError error => error
            },
            BlockchainType.Dash => await client.GetDashBlockchainInfoAsync(chainId, cancellationToken) switch
            {
                BlockCypherDashBlockchainResponse dto => new BlockchainStateSnapshot<BlockCypherDashBlockchainResponse>
                {
                    BlockchainType = blockchainType,
                    ChainId = chainId,
                    RequestedAt = requestedAt,
                    BlockHash = dto.Hash,
                    BlockHeight = dto.Height,
                    RawResponse = dto
                },
                BlockCypherCallError error => error
            },
            BlockchainType.Litecoin => await client.GetLitecoinBlockchainInfoAsync(chainId, cancellationToken) switch
            {
                BlockCypherLitecoinBlockchainResponse dto => new BlockchainStateSnapshot<BlockCypherLitecoinBlockchainResponse>
                {
                    BlockchainType = blockchainType,
                    ChainId = chainId,
                    RequestedAt = requestedAt,
                    BlockHash = dto.Hash,
                    BlockHeight = dto.Height,
                    RawResponse = dto
                },
                BlockCypherCallError error => error
            },
            BlockchainType.Ethereum => await client.GetEthereumBlockchainInfoAsync(chainId, cancellationToken) switch
            {
                BlockCypherEthereumBlockchainResponse dto => new BlockchainStateSnapshot<BlockCypherEthereumBlockchainResponse>
                {
                    BlockchainType = blockchainType,
                    ChainId = chainId,
                    RequestedAt = requestedAt,
                    BlockHash = dto.Hash,
                    BlockHeight = dto.Height,
                    RawResponse = dto
                },
                BlockCypherCallError error => error
            },
            _ => throw new ArgumentOutOfRangeException(nameof(blockchainType), blockchainType, null)
        };
    }

    private readonly record struct WorkItem
    {
        public required long EnqueuedAtTimestamp { get; init; }
        public TaskCompletionSource<TrackNowResult>? SnapshotReceiver { get; init; }
    }

    private readonly union BuildSnapshotResult(BlockchainStateSnapshot, BlockCypherCallError);
}