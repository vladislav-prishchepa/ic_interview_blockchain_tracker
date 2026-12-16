namespace IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;

public sealed record BlockchainSnapshotResponse<TResponse>(DateTime SnapshotRequestedAt, TResponse ResponseDto);
