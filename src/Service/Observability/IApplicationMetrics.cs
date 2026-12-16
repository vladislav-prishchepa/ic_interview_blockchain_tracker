using IC.Interview.BlockchainTracker.Service.BlockCypher;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.Observability;

public interface IApplicationMetrics
{
    void OnBlockchainTrackerWorkItemDequeued(BlockchainType type, ChainId chainId, TimeSpan queueWaitDuration);
    void OnBlockCypherApiCallSucceeded(BlockchainType type, ChainId chainId);
    void OnBlockCypherApiCallFailed(BlockchainType type, ChainId chainId, BlockCypherCallErrorKind errorKind);
    void OnBlockCypherRateLimiterWaitComplete(TimeSpan waitDuration);
    void OnBlockCypherSnapshotPersistenceWaitComplete(TimeSpan waitDuration);
    void OnBlockCypherServerLimitRemainingReceived(int remainingLimit);
    void PushLastKnownHeightPerChain(IReadOnlyList<CurrentChainHeight> lastKnownHeightPerChain);
}
