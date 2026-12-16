using IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;

namespace IC.Interview.BlockchainTracker.Service.Repositories;

public interface IBlockchainDataRepository
{
    Task SaveBatchAsync(
        IPostgreSqlPrimaryTransactionalContext context,
        IReadOnlyList<BlockchainStateSnapshot> commandsBatch,
        CancellationToken cancellationToken);

    IAsyncEnumerable<BlockchainSnapshotResponse<TBlockCypherResponse>> GetSnapshotHistoryAsync<TBlockCypherResponse>(
        IPostgreSqlReplicaContext context,
        ChainId chainId,
        DateTime newestBound,
        int maxCount,
        CancellationToken cancellationToken)
        where TBlockCypherResponse : class, IBlockCypherResponse;

    Task<IReadOnlyList<CurrentChainHeight>> GetLastKnownHeightForAllAsync(
        IPostgreSqlPrimaryNonTransactionalContext context,
        CancellationToken cancellationToken);
}