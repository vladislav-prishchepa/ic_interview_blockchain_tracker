using IC.Interview.BlockchainTracker.Service.BlockCypher;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.Services;

public sealed class BlockchainManualTracker : IBlockchainManualTracker
{
    private readonly IBlockCypherTracker _tracker;

    public BlockchainManualTracker(IBlockCypherTracker tracker)
    {
        _tracker = tracker;
    }

    public async Task<TrackNowResult<BlockCypherBitcoinBlockchainResponse>> TrackBitcoinAsync(
        ChainId chainId,
        CancellationToken cancellationToken)
    {
        var result = await _tracker.TrackNowAsync(BlockchainType.Bitcoin, chainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot snapshot => (BlockchainStateSnapshot<BlockCypherBitcoinBlockchainResponse>)snapshot,
            TrackNowError error => error
        };
    }

    public async Task<TrackNowResult<BlockCypherDashBlockchainResponse>> TrackDashAsync(
        ChainId chainId,
        CancellationToken cancellationToken)
    {
        var result = await _tracker.TrackNowAsync(BlockchainType.Dash, chainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot snapshot => (BlockchainStateSnapshot<BlockCypherDashBlockchainResponse>)snapshot,
            TrackNowError error => error
        };
    }

    public async Task<TrackNowResult<BlockCypherLitecoinBlockchainResponse>> TrackLitecoinAsync(
        ChainId chainId,
        CancellationToken cancellationToken)
    {
        var result = await _tracker.TrackNowAsync(BlockchainType.Litecoin, chainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot snapshot => (BlockchainStateSnapshot<BlockCypherLitecoinBlockchainResponse>)snapshot,
            TrackNowError error => error
        };
    }

    public async Task<TrackNowResult<BlockCypherEthereumBlockchainResponse>> TrackEthereumAsync(
        ChainId chainId,
        CancellationToken cancellationToken)
    {
        var result = await _tracker.TrackNowAsync(BlockchainType.Ethereum, chainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot snapshot => (BlockchainStateSnapshot<BlockCypherEthereumBlockchainResponse>)snapshot,
            TrackNowError error => error
        };
    }
}
