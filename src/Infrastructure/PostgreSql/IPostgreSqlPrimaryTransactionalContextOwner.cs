namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public interface IPostgreSqlPrimaryTransactionalContextOwner : IAsyncDisposable
{
    IPostgreSqlPrimaryTransactionalContext Context { get; }
    Task CommitAsync(CancellationToken cancellationToken);
    Task RollbackAsync(CancellationToken cancellationToken);
}
