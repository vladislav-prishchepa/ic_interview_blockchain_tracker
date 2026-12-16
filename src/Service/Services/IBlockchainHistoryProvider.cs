using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.Services;

public interface IBlockchainHistoryProvider
{
    IAsyncEnumerable<BlockchainSnapshotResponse<TBlockchainResponse>> GetSnapshotHistoryAsync<TBlockchainResponse>(
        ChainId chainId,
        DateTime newestBound,
        int maxCount,
        CancellationToken cancellationToken)
        where TBlockchainResponse : class, IBlockCypherResponse;
}
