using IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;
using NpgsqlTypes;
using System.Data;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace IC.Interview.BlockchainTracker.Service.Repositories;

public sealed class BlockchainDataRepository : IBlockchainDataRepository
{
    public async Task SaveBatchAsync(
        IPostgreSqlPrimaryTransactionalContext context,
        IReadOnlyList<BlockchainStateSnapshot> commandsBatch,
        CancellationToken cancellationToken)
    {
        if (commandsBatch.Count < 1)
            return;

        await using var batch = context.CreateBatch();

        foreach (var snapshot in commandsBatch)
        {
            var command = batch.CreateBatchCommand();
            command.CommandText =
                """
                insert into blockchain_snapshot (type, chain_id, created_at, block_height, block_hash, data)
                values ($1, $2, $3, $4, $5, $6)
                """;
            command.Parameters.AddWithValue(snapshot.BlockchainType.ToString());
            command.Parameters.AddWithValue(snapshot.ChainId.Value);
            command.Parameters.AddWithValue(snapshot.RequestedAt);
            command.Parameters.AddWithValue(snapshot.BlockHeight.Value);
            command.Parameters.AddWithValue(snapshot.BlockHash.Value);
            command.Parameters.AddWithValue(NpgsqlDbType.Jsonb, snapshot.GetRawResponseUntyped());

            batch.BatchCommands.Add(command);
        }

        await batch.ExecuteNonQueryAsync(cancellationToken);
    }

    public async IAsyncEnumerable<BlockchainSnapshotResponse<TBlockCypherResponse>> GetSnapshotHistoryAsync<TBlockCypherResponse>(
        IPostgreSqlReplicaContext context,
        ChainId chainId,
        DateTime newestBound,
        int maxCount,
        [EnumeratorCancellation] CancellationToken cancellationToken)
        where TBlockCypherResponse : class, IBlockCypherResponse
    {
        await using var command = context.CreateCommand();
        command.CommandText =
            """
            select
                 created_at
                ,block_height
                ,block_hash
                ,data
            from blockchain_snapshot
            where
                type = $1
                and chain_id = $2
                and created_at < $3
            order by created_at desc
            limit $4
            """;
        command.Parameters.AddWithValue(TBlockCypherResponse.BlockchainType.ToString("G"));
        command.Parameters.AddWithValue(chainId.Value);
        command.Parameters.AddWithValue(newestBound);
        command.Parameters.AddWithValue(maxCount);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleResult, cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var createdAt = reader.GetDateTime(0).ToUniversalTime();
            var height = new BlockHeight(reader.GetInt64(1));
            var hash = new BlockHash(reader.GetString(2));
            using var json = await reader.GetFieldValueAsync<JsonDocument>(3, cancellationToken);
            var typed = json.RootElement.Deserialize<TBlockCypherResponse>();
            if (typed is null)
                throw new InvalidOperationException($"Unable to deserialize {TBlockCypherResponse.BlockchainType} snapshot {hash} ({height}) created at {createdAt:O}.");

            yield return new(createdAt, typed);
        }
    }

    public async Task<IReadOnlyList<CurrentChainHeight>> GetLastKnownHeightForAllAsync(
        IPostgreSqlPrimaryNonTransactionalContext context,
        CancellationToken cancellationToken)
    {
        await using var command = context.CreateCommand();
        command.CommandText =
            """
            WITH RECURSIVE latest AS (
                (
                    SELECT type, chain_id, block_height, created_at
                    FROM blockchain_snapshot
                    ORDER BY type, chain_id, created_at DESC
                    LIMIT 1
                )
                UNION ALL
                SELECT next_row.type, next_row.chain_id, next_row.block_height, next_row.created_at
                FROM latest l
                CROSS JOIN LATERAL (
                    SELECT type, chain_id, block_height, created_at
                    FROM blockchain_snapshot b
                    WHERE (b.type, b.chain_id) > (l.type, l.chain_id)
                    ORDER BY b.type, b.chain_id, b.created_at DESC
                    LIMIT 1
                ) next_row
            )
            SELECT
                 type
                ,chain_id
                ,block_height
            FROM latest;
            """;

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleResult, cancellationToken);
        var result = new List<CurrentChainHeight>();

        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(new(
                Enum.Parse<BlockchainType>(reader.GetString(0)),
                new ChainId(reader.GetString(1)),
                new BlockHeight(reader.GetInt64(2))));
        }

        return result;
    }
}
