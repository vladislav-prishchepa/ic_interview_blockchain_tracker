using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher;

public sealed class BlockCypherChain
{
    public required BlockchainType Type { get; init; }
    public required ChainId ChainId { get; init; }
}
