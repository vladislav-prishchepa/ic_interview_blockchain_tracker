namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

#pragma warning disable CA1815
public readonly union BlockCypherCallResult<TSuccess>(TSuccess, BlockCypherCallError);
#pragma warning restore CA1815

public sealed record BlockCypherCallError(BlockCypherCallErrorKind Kind, string Details);

public enum BlockCypherCallErrorKind
{
    Unknown,
    NetworkIssue,
    ServerError,
    Unauthorized,
    UnsupportedChain,
    RateLimit,
    Timeout,
    ApiProtocolError
};

