using System.Data;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public interface IPostgreSqlPrimaryContextFactory
{
    internal PlatformPostgreSqlTargetInfo TargetInfo { get; }

    [MustDisposeResource]
    Task<IPostgreSqlPrimaryTransactionalContextOwner> CreateAsync(
        CancellationToken cancellationToken);

    [MustDisposeResource]
    Task<IPostgreSqlPrimaryTransactionalContextOwner> CreateAsync(
        IsolationLevel isolationLevel,
        CancellationToken cancellationToken);

    [MustDisposeResource]
    Task<IPostgreSqlPrimaryNonTransactionalContextOwner> CreateNonTransactionalAsync(
        CancellationToken cancellationToken);
}
