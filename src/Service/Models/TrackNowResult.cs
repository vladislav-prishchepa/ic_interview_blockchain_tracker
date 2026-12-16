namespace IC.Interview.BlockchainTracker.Service.Models;


#pragma warning disable CA1815
public readonly union TrackNowResult(BlockchainStateSnapshot, TrackNowError);
public readonly union TrackNowResult<TResponse>(BlockchainStateSnapshot<TResponse>, TrackNowError) where TResponse : class;

public enum TrackNowError
{
    UnsupportedChain = 1,
    Busy,
    BlockCypherCallError,
    InternalError
}

#pragma warning restore CA1815
