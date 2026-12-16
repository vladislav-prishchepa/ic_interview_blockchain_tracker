using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public interface IPostgreSqlReplicaContextFactory
{
    internal PlatformPostgreSqlTargetInfo TargetInfo { get; }

    [MustDisposeResource]
    Task<IPostgreSqlReplicaContextOwner> CreateAsync(
        CancellationToken cancellationToken);
}
