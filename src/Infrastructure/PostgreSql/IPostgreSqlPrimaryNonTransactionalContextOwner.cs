namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public interface IPostgreSqlPrimaryNonTransactionalContextOwner : IAsyncDisposable
{
    IPostgreSqlPrimaryNonTransactionalContext Context { get; }
}
