using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlPrimaryTransactionalContextOwner : IPostgreSqlPrimaryTransactionalContextOwner
{
    private readonly NpgsqlConnection _connection;
    private readonly NpgsqlTransaction _transaction;
    private readonly PlatformPostgreSqlPrimaryTransactionalContext _context;

    public PlatformPostgreSqlPrimaryTransactionalContextOwner(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        _connection = connection;
        _transaction = transaction;
        _context = new(_connection, _transaction);
    }

    public IPostgreSqlPrimaryTransactionalContext Context => _context;
    public Task CommitAsync(CancellationToken cancellationToken) => _transaction.CommitAsync(cancellationToken);
    public Task RollbackAsync(CancellationToken cancellationToken) => _transaction.RollbackAsync(cancellationToken);
    public async ValueTask DisposeAsync()
    {
        try
        {
            await _transaction.DisposeAsync();
        }
        finally
        {
            await _connection.DisposeAsync();
        }
    }
}
