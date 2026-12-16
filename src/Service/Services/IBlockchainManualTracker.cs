using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.Services;

public interface IBlockchainManualTracker
{
    Task<TrackNowResult<BlockCypherBitcoinBlockchainResponse>> TrackBitcoinAsync(
        ChainId chainId,
        CancellationToken cancellationToken);

    Task<TrackNowResult<BlockCypherDashBlockchainResponse>> TrackDashAsync(
        ChainId chainId,
        CancellationToken cancellationToken);

    Task<TrackNowResult<BlockCypherLitecoinBlockchainResponse>> TrackLitecoinAsync(
        ChainId chainId,
        CancellationToken cancellationToken);

    Task<TrackNowResult<BlockCypherEthereumBlockchainResponse>> TrackEthereumAsync(
        ChainId chainId,
        CancellationToken cancellationToken);
}