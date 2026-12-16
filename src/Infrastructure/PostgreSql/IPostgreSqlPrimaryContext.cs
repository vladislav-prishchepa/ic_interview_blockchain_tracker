using JetBrains.Annotations;
using Npgsql;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public interface IPostgreSqlPrimaryContext
{
    [MustDisposeResource]
    NpgsqlCommand CreateCommand();

    [MustDisposeResource]
    NpgsqlBatch CreateBatch();
}
