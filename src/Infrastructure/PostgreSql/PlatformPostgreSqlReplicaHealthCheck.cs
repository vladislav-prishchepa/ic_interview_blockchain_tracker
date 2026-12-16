using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

internal sealed class PlatformPostgreSqlReplicaHealthCheck : IHealthCheck
{
    private readonly IPostgreSqlReplicaContextFactory _contextFactory;

    public PlatformPostgreSqlReplicaHealthCheck(IPostgreSqlReplicaContextFactory contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var reportData = PlatformPostgreSqlHealthCheckDataHelper.CreateHealthCheckData(_contextFactory.TargetInfo);
        try
        {
            await using var contextOwner = await _contextFactory.CreateAsync(cancellationToken);
            await using var command = contextOwner.Context.CreateCommand();
            command.CommandText =
                """
                show server_version
                """;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            var serverVersion = reader.GetString(0);
            reportData.Add("server_version", serverVersion);
            return HealthCheckResult.Healthy(data: reportData);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            return new(
                context.Registration.FailureStatus,
                "An error occurred while checking the health of the PostgreSQL replica database.",
                exception,
                reportData);
        }
    }
}
