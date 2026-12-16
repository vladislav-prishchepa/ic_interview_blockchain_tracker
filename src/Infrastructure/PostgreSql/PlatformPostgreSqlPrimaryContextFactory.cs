using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using System.Data;
using System.Text.Encodings.Web;
using IC.Interview.BlockchainTracker.Infrastructure.Options;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlPrimaryContextFactory : IPostgreSqlPrimaryContextFactory, IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;

    public PlatformPostgreSqlPrimaryContextFactory(
        IOptions<PlatformServiceOptions> serviceOptions,
        IOptions<PlatformPostgreSqlOptions> postgresOptions,
        ILoggerFactory loggerFactory)
    {
        var connectionSettings = postgresOptions.Value.Primary;

        var connectionStringBuilder = new NpgsqlConnectionStringBuilder
        {
            Host = connectionSettings.Host,
            Port = connectionSettings.Port ?? 5432,
            Database = connectionSettings.Database,
            Username = connectionSettings.Username,
            Password = connectionSettings.Password,
            Enlist = false,
            ApplicationName = serviceOptions.Value.Name,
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

        sourceBuilder.Name = "primary";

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

    public async Task<IPostgreSqlPrimaryTransactionalContextOwner> CreateAsync(CancellationToken cancellationToken)
    {
        var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        try
        {
            var transaction = await connection.BeginTransactionAsync(cancellationToken);
            return new PlatformPostgreSqlPrimaryTransactionalContextOwner(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<IPostgreSqlPrimaryTransactionalContextOwner> CreateAsync(IsolationLevel isolationLevel, CancellationToken cancellationToken)
    {
        var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        try
        {
            var transaction = await connection.BeginTransactionAsync(isolationLevel, cancellationToken);
            return new PlatformPostgreSqlPrimaryTransactionalContextOwner(connection, transaction);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task<IPostgreSqlPrimaryNonTransactionalContextOwner> CreateNonTransactionalAsync(CancellationToken cancellationToken)
    {
        var connection = await _dataSource.OpenConnectionAsync(cancellationToken);
        try
        {
            return new PlatformPostgreSqlPrimaryNonTransactionalContextOwner(connection);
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
