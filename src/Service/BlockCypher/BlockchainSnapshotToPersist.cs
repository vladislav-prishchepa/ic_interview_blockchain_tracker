using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public sealed record BlockchainSnapshotToPersist
{
    public required BlockchainStateSnapshot Snapshot { get; init; }
    public required long BuildAtTimestamp { get; init; }
    public required IReadOnlyList<TaskCompletionSource<TrackNowResult>>? Callers { get; init; }
}
