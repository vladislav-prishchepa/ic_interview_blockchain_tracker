using System.Diagnostics.Metrics;
using IC.Interview.BlockchainTracker.Service.BlockCypher;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.Observability;

public sealed class ApplicationMetrics : IApplicationMetrics, IDisposable
{
    private readonly Meter _meter;

    public ApplicationMetrics(IMeterFactory meterFactory)
    {
        _meter = meterFactory.Create("Application");

        _blockchainTrackerWorkItemQueueWaitHistogram = _meter.CreateHistogram<double>(
            "ic.blockchain_tracker.tracker.queue_wait",
            "seconds",
            advice: new()
            {
                HistogramBucketBoundaries = [0.05, 0.1, 0.5, 1, 2, 5, 10, 30, 60, 120]
            });

        _blockCypherCallResultCounter = _meter.CreateCounter<long>(
            "ic.blockchain_tracker.block_cypher.api_result");

        _blockCypherRateLimiterWaitHistogram = _meter.CreateHistogram<double>(
            "ic.blockchain_tracker.block_cypher.rate_limiter_wait",
            "seconds",
            advice: new()
            {
                HistogramBucketBoundaries = [0.5, 1, 2, 5, 10, 30, 60, 120, 240, 300, 360]
            });

        _blockCypherPersistanceLagHistogram = _meter.CreateHistogram<double>(
            "ic.blockchain_tracker.block_cypher.persistence_lag",
            "seconds",
            advice: new()
            {
                HistogramBucketBoundaries = [0.05, 0.1, 0.5, 1, 2, 5, 10, 30, 60, 120]
            });

        _blockCypherServerLimitRemaining = _meter.CreateGauge<int>(
            "ic.blockchain_tracker.block_cypher.server_limit_remaining");

        _meter.CreateObservableGauge(
            "ic.blockchain_tracker.last_snapshot_block_height",
            () =>
            {
                var data = _lastHeightPerChainData;
                return data.Select(static chain => new Measurement<long>(
                    chain.Height.Value,
                    new("blockchain_type", chain.BlockchainType.ToString()),
                    new ("chain_id", chain.ChainId.Value)));
            });
    }

    public void Dispose()
    {
        _meter.Dispose();
    }

    private readonly Histogram<double> _blockchainTrackerWorkItemQueueWaitHistogram;
    public void OnBlockchainTrackerWorkItemDequeued(BlockchainType type, ChainId chainId, TimeSpan queueWaitDuration)
    {
        _blockchainTrackerWorkItemQueueWaitHistogram.Record(
            queueWaitDuration.TotalSeconds,
            new("blockchain_type", type.ToString()),
            new("chain_id", chainId.Value));
    }

    private readonly Counter<long> _blockCypherCallResultCounter;
    public void OnBlockCypherApiCallSucceeded(BlockchainType type, ChainId chainId)
    {
        _blockCypherCallResultCounter.Add(
            1,
            new("blockchain_type", type.ToString()),
            new("chain_id", chainId.Value),
            new("result", "Ok"));
    }
    public void OnBlockCypherApiCallFailed(BlockchainType type, ChainId chainId, BlockCypherCallErrorKind errorKind)
    {
        _blockCypherCallResultCounter.Add(
            1,
            new("blockchain_type", type.ToString()),
            new("chain_id", chainId.Value),
            new("result", errorKind.ToString()));
    }

    private readonly Histogram<double> _blockCypherRateLimiterWaitHistogram;
    public void OnBlockCypherRateLimiterWaitComplete(TimeSpan waitDuration)
    {
        _blockCypherRateLimiterWaitHistogram.Record(waitDuration.TotalSeconds);
    }

    private readonly Histogram<double> _blockCypherPersistanceLagHistogram;
    public void OnBlockCypherSnapshotPersistenceWaitComplete(TimeSpan waitDuration)
    {
        _blockCypherPersistanceLagHistogram.Record(waitDuration.TotalSeconds);
    }

    private readonly Gauge<int> _blockCypherServerLimitRemaining;
    public void OnBlockCypherServerLimitRemainingReceived(int remainingLimit)
    {
        _blockCypherServerLimitRemaining.Record(remainingLimit);
    }

    private IReadOnlyList<CurrentChainHeight> _lastHeightPerChainData = [];

    public void PushLastKnownHeightPerChain(IReadOnlyList<CurrentChainHeight> lastKnownHeightPerChain)
    {
        _lastHeightPerChainData = lastKnownHeightPerChain;
    }
}
