using IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;
using IC.Interview.BlockchainTracker.Service.Repositories;
using System.Runtime.CompilerServices;

namespace IC.Interview.BlockchainTracker.Service.Services;

public sealed class BlockchainHistoryProvider : IBlockchainHistoryProvider
{
    private readonly IPostgreSqlReplicaContextFactory _postgresReplica;
    private readonly IBlockchainDataRepository _dataRepository;

    public BlockchainHistoryProvider(
        IPostgreSqlReplicaContextFactory postgresReplica,
        IBlockchainDataRepository dataRepository)
    {
        _postgresReplica = postgresReplica;
        _dataRepository = dataRepository;
    }

    public async IAsyncEnumerable<BlockchainSnapshotResponse<TBlockCypherResponse>> GetSnapshotHistoryAsync<TBlockCypherResponse>(
        ChainId chainId,
        DateTime newestBound,
        int maxCount,
        [EnumeratorCancellation] CancellationToken cancellationToken)
        where TBlockCypherResponse : class, IBlockCypherResponse
    {
        await using var contextOwner = await _postgresReplica.CreateAsync(cancellationToken);

        await foreach (var item in _dataRepository.GetSnapshotHistoryAsync<TBlockCypherResponse>(
                           contextOwner.Context,
                           chainId,
                           newestBound,
                           maxCount,
                           cancellationToken))
        {
            yield return item;
        }
    }
}
