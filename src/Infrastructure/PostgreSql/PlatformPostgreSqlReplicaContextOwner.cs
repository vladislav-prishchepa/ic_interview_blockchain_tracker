using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlReplicaContextOwner : IPostgreSqlReplicaContextOwner
{
    private readonly NpgsqlConnection _connection;
    private readonly PlatformPostgreSqlReplicaContext _context;

    public PlatformPostgreSqlReplicaContextOwner(NpgsqlConnection connection)
    {
        _connection = connection;
        _context = new PlatformPostgreSqlReplicaContext(_connection);
    }

    public IPostgreSqlReplicaContext Context => _context;

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}
