using Microsoft.Extensions.Logging;
using Npgsql;
using System.Text.Encodings.Web;
using IC.Interview.BlockchainTracker.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlReplicaContextFactory : IPostgreSqlReplicaContextFactory, IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;

    public PlatformPostgreSqlReplicaContextFactory(
        IOptions<PlatformServiceOptions> serviceOptions,
        IOptions<PlatformPostgreSqlOptions> postgresOptions,
        ILoggerFactory loggerFactory)
    {
        var connectionSettings = postgresOptions.Value.Replica ?? postgresOptions.Value.Primary;

        var connectionStringBuilder = new NpgsqlConnectionStringBuilder
        {
            Host = connectionSettings.Host,
            Port = connectionSettings.Port ?? 5432,
            Database = connectionSettings.Database,
            Username = connectionSettings.Username,
            Password = connectionSettings.Password,
            Enlist = false,
            ApplicationName = serviceOptions.Value.Name,
            Options = "-c default_transaction_read_only=on",
            MaxPoolSize = 10
        };

        var sourceBuilder = new NpgsqlDataSourceBuilder(connectionStringBuilder.ConnectionString)
            .ConfigureJsonOptions(new()
            {
                AllowOutOfOrderMetadataProperties = true,
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            })
            .UseLoggerFactory(loggerFactory)
            .EnableUnmappedTypes()
            .EnableDynamicJson()
            .EnableRecordsAsTuples();

        sourceBuilder.Name = "replica";

        _dataSource = sourceBuilder.Build();
        TargetInfo = new()
        {
            Host = connectionStringBuilder.Host,
            Port = connectionStringBuilder.Port,
            Database = connectionStringBuilder.Database,
            Username = connectionStringBuilder.Username
        };
    }

    public PlatformPostgreSqlTargetInfo TargetInfo { get; }

    public async Task<IPostgreSqlReplicaContextOwner> CreateAsync(CancellationToken cancellationToken)
    {
        var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        try
        {
            return new PlatformPostgreSqlReplicaContextOwner(connection);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _dataSource.DisposeAsync();
    }
}
