namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public interface IPostgreSqlReplicaContextOwner : IAsyncDisposable
{
    IPostgreSqlReplicaContext Context { get; }
}
