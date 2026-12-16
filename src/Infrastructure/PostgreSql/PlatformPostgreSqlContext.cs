using JetBrains.Annotations;
using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal abstract class PlatformPostgreSqlContext
{
    private readonly NpgsqlConnection _connection;
    private readonly NpgsqlTransaction? _transaction;

    protected PlatformPostgreSqlContext(NpgsqlConnection connection, NpgsqlTransaction? transaction)
    {
        _connection = connection;
        _transaction = transaction;
    }

    [MustDisposeResource]
    public NpgsqlCommand CreateCommand()
    {
        var command = _connection.CreateCommand();
        command.Transaction = _transaction;
        return command;
    }

    [MustDisposeResource]
    public NpgsqlBatch CreateBatch()
    {
        var batch = _connection.CreateBatch();
        batch.Transaction = _transaction;
        return batch;
    }
}
