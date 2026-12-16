using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public interface IBlockCypherClient
{
    Task<BlockCypherCallResult<BlockCypherEthereumBlockchainResponse>> GetEthereumBlockchainInfoAsync(
        ChainId chain,
        CancellationToken cancellationToken);

    Task<BlockCypherCallResult<BlockCypherBitcoinBlockchainResponse>> GetBitcoinBlockchainInfoAsync(
        ChainId chain,
        CancellationToken cancellationToken);

    Task<BlockCypherCallResult<BlockCypherLitecoinBlockchainResponse>> GetLitecoinBlockchainInfoAsync(
        ChainId chain,
        CancellationToken cancellationToken);

    Task<BlockCypherCallResult<BlockCypherDashBlockchainResponse>> GetDashBlockchainInfoAsync(
        ChainId chain,
        CancellationToken cancellationToken);
}
