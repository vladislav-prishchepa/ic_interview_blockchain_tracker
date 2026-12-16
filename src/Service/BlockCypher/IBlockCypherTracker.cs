using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public interface IBlockCypherTracker
{
    Task<TrackNowResult> TrackNowAsync(
        BlockchainType blockchainType,
        ChainId chainId,
        CancellationToken cancellationToken);
}
