using System.Collections.Frozen;
using System.Threading.Tasks.Dataflow;
using IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;
using IC.Interview.BlockchainTracker.Service.Models;
using IC.Interview.BlockchainTracker.Service.Observability;
using IC.Interview.BlockchainTracker.Service.Repositories;
using Microsoft.Extensions.Options;
using Npgsql;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public sealed class BlockCypherTracker : BackgroundService, IBlockCypherTracker, IAsyncDisposable
{
    private readonly IPostgreSqlPrimaryContextFactory _postgresPrimary;
    private readonly IBlockchainDataRepository _repository;
    private readonly IApplicationMetrics _applicationMetrics;
    private readonly IHostApplicationLifetime _applicationLifetime;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<BlockCypherTracker> _logger;

    private readonly FrozenDictionary<TrackerKey, ChainTracker> _chainTrackers;
    private readonly BatchBlock<BlockchainSnapshotToPersist> _snapshotBatchBlock;
    private readonly ActionBlock<BlockchainSnapshotToPersist[]> _snapshotPersistenceBlock;
    private readonly ITimer _batchTriggerTimer;
    private readonly ITimer _trackingTickTimer;
    private readonly CancellationTokenSource _stoppingToken;

    public BlockCypherTracker(
        IOptions<BlockCypherOptions> options,
        IServiceProvider serviceProvider,
        IPostgreSqlPrimaryContextFactory postgresPrimary,
        IBlockchainDataRepository repository,
        IApplicationMetrics applicationMetrics,
        IHostApplicationLifetime applicationLifetime,
        TimeProvider timeProvider,
        ILogger<BlockCypherTracker> logger)
    {
        _postgresPrimary = postgresPrimary;
        _repository = repository;
        _applicationMetrics = applicationMetrics;
        _applicationLifetime = applicationLifetime;
        _timeProvider = timeProvider;
        _logger = logger;

        _stoppingToken = new();

        // using TPL DataFlow with bounded capacity for backpressure: don't keep fetching new
        // data from BlockCypher if we save it slowly (for any reason incl. transient errors)

        const int maxBatchSize = 10;
        _snapshotBatchBlock = new(
            maxBatchSize,
            new()
            {
                BoundedCapacity = maxBatchSize * 2
            });
        _snapshotPersistenceBlock = new(
            SaveSnapshotBatchAsync,
            new()
            {
                // disable concurrent write for better performance
                MaxDegreeOfParallelism = 1,
                BoundedCapacity = 1
            });
        _snapshotBatchBlock.LinkTo(
            _snapshotPersistenceBlock,
            new DataflowLinkOptions
            {
                PropagateCompletion = true
            });

        _batchTriggerTimer = timeProvider.CreateTimer(
            _ => _snapshotBatchBlock.TriggerBatch(),
            null,
            TimeSpan.FromSeconds(1),
            TimeSpan.FromSeconds(1));

        var snapshotTarget = _snapshotBatchBlock as ITargetBlock<BlockchainSnapshotToPersist>;

        var trackers = new Dictionary<TrackerKey, ChainTracker>();
        foreach (var chainId in options.Value.BitcoinChainIds?.Distinct() ?? [])
        {
            trackers.Add(
                new(BlockchainType.Bitcoin, chainId),
                ActivatorUtilities.CreateInstance<ChainTracker>(serviceProvider, BlockchainType.Bitcoin, chainId, snapshotTarget));
        }
        foreach (var chainId in options.Value.DashChainIds?.Distinct() ?? [])
        {
            trackers.Add(
                new(BlockchainType.Dash, chainId),
                ActivatorUtilities.CreateInstance<ChainTracker>(serviceProvider, BlockchainType.Dash, chainId, snapshotTarget));
        }
        foreach (var chainId in options.Value.LitecoinChainIds?.Distinct() ?? [])
        {
            trackers.Add(
                new(BlockchainType.Litecoin, chainId),
                ActivatorUtilities.CreateInstance<ChainTracker>(serviceProvider, BlockchainType.Litecoin, chainId, snapshotTarget));
        }
        foreach (var chainId in options.Value.EthereumChainIds?.Distinct() ?? [])
        {
            trackers.Add(
                new(BlockchainType.Ethereum, chainId),
                ActivatorUtilities.CreateInstance<ChainTracker>(serviceProvider, BlockchainType.Ethereum, chainId, snapshotTarget));
        }
        _chainTrackers = trackers.ToFrozenDictionary();

        _trackingTickTimer = timeProvider.CreateTimer(
            _ =>
            {
                foreach (var chainTracker in _chainTrackers.Values)
                {
                    chainTracker.TriggerSnapshotFetch(null);
                }
            },
            null,
            TimeSpan.Zero,
            TimeSpan.FromSeconds(options.Value.FetchIntervalSeconds));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.WhenAll(_chainTrackers.Values.Select(tracker => tracker.ExecuteAsync(stoppingToken)));
        _snapshotBatchBlock.Complete();
        _stoppingToken.CancelAfter(TimeSpan.FromSeconds(10));
        await _snapshotPersistenceBlock.Completion;
    }

    private async Task SaveSnapshotBatchAsync(BlockchainSnapshotToPersist[] batch)
    {
        if (batch.Length < 1)
            return;

        var cancellationToken = _stoppingToken.Token;
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await using var contextOwner = await _postgresPrimary.CreateAsync(cancellationToken);

                await _repository.SaveBatchAsync(
                    contextOwner.Context,
                    batch
                        .Select(static x => x.Snapshot)
                        .ToArray(),
                    cancellationToken);

                await contextOwner.CommitAsync(cancellationToken);

                foreach (var item in batch)
                {
                    var persistenceLag = _timeProvider.GetElapsedTime(item.BuildAtTimestamp);
                    _applicationMetrics.OnBlockCypherSnapshotPersistenceWaitComplete(persistenceLag);

                    if (item.Callers is not null)
                    {
                        foreach (var tcs in item.Callers)
                            tcs.TrySetResult(item.Snapshot);
                    }
                }
                return;
            }
            catch (NpgsqlException exception) when (exception.IsTransient)
            {
                // retry on transient error to persist received snapshots
                await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                foreach (var item in batch)
                {
                    if (item.Callers is not null)
                    {
                        foreach (var tcs in item.Callers)
                            tcs.TrySetCanceled();
                    }
                }

                return;
            }
            catch (Exception exception)
            {
                foreach (var item in batch)
                {
                    if (item.Callers is not null)
                    {
                        foreach (var tcs in item.Callers)
                            tcs.TrySetException(exception);
                    }
                }

                _logger.LogCritical(exception, "Unexpected error occurred during blockchain snapshot write");
                _applicationLifetime.StopApplication();
                return;
            }
        }
    }

    public async Task<TrackNowResult> TrackNowAsync(
        BlockchainType blockchainType,
        ChainId chainId,
        CancellationToken cancellationToken)
    {
        if (!_chainTrackers.TryGetValue(new(blockchainType, chainId), out var tracker))
            return TrackNowError.UnsupportedChain;

        var tcs = new TaskCompletionSource<TrackNowResult>(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var cancellationRegistration = cancellationToken.UnsafeRegister(
            _ => tcs.TrySetCanceled(cancellationToken),
            null);

        try
        {
            tracker.TriggerSnapshotFetch(tcs);
            return await tcs.Task;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Manual blockchain tracking failed with unexpected error");
            return TrackNowError.InternalError;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _trackingTickTimer.DisposeAsync();
        await _batchTriggerTimer.DisposeAsync();
        _stoppingToken.Dispose();
    }

    private readonly record struct TrackerKey(BlockchainType BlockchainType, ChainId ChainId);
}
