namespace IC.Interview.BlockchainTracker.Service.Models;

public sealed record CurrentChainHeight(
    BlockchainType BlockchainType,
    ChainId ChainId,
    BlockHeight Height);
