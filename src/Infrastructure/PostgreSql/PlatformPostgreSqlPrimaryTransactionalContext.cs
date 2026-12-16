using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlPrimaryTransactionalContext : PlatformPostgreSqlContext, IPostgreSqlPrimaryTransactionalContext
{
    public PlatformPostgreSqlPrimaryTransactionalContext(NpgsqlConnection connection, NpgsqlTransaction transaction)
        : base(connection, transaction)
    {
    }
}
