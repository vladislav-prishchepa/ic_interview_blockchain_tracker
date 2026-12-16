namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public interface IBlockCypherRateLimiter
{
    Task WaitForNextCallAsync(CancellationToken cancellationToken);
    void SetRetryAfter(TimeSpan retryAfter);
}
