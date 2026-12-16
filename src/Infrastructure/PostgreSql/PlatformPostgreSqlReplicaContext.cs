using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlReplicaContext : PlatformPostgreSqlContext, IPostgreSqlReplicaContext
{
    public PlatformPostgreSqlReplicaContext(NpgsqlConnection connection)
        : base(connection, null)
    {
    }
}
