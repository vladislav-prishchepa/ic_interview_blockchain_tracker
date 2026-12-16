using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;

public interface IBlockCypherResponse
{
    static abstract BlockchainType BlockchainType { get; }
}
