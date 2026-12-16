using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlPrimaryNonTransactionalContextOwner : IPostgreSqlPrimaryNonTransactionalContextOwner
{
    private readonly NpgsqlConnection _connection;
    private readonly PlatformPostgreSqlPrimaryNonTransactionalContext _context;

    public PlatformPostgreSqlPrimaryNonTransactionalContextOwner(NpgsqlConnection connection)
    {
        _connection = connection;
        _context = new(_connection);
    }

    public IPostgreSqlPrimaryNonTransactionalContext Context => _context;

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}
