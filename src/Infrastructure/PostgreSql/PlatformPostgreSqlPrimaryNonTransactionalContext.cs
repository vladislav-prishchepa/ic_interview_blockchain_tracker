using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlPrimaryNonTransactionalContext : PlatformPostgreSqlContext, IPostgreSqlPrimaryNonTransactionalContext
{
    public PlatformPostgreSqlPrimaryNonTransactionalContext(NpgsqlConnection connection)
        : base(connection, null)
    {
    }
}
