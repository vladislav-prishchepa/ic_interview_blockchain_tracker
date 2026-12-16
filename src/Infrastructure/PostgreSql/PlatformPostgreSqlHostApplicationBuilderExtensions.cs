using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;

public static class PlatformPostgreSqlHostApplicationBuilderExtensions
{
    extension(IHostApplicationBuilder builder)
    {
        public void UsePostgreSql()
        {
            builder.Services
                .AddOptions<PlatformPostgreSqlOptions>()
                .BindConfiguration("Platform:PostgreSql")
                .Configure(static _ =>
                {

                })
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.Services.AddSingleton<IPostgreSqlPrimaryContextFactory, PlatformPostgreSqlPrimaryContextFactory>();
            builder.Services.AddSingleton<IPostgreSqlReplicaContextFactory, PlatformPostgreSqlReplicaContextFactory>();

            builder.Services.AddHealthChecks()
                .AddCheck<PlatformPostgreSqlPrimaryHealthCheck>("postgres.primary", HealthStatus.Unhealthy)
                .AddCheck<PlatformPostgreSqlPrimaryHealthCheck>("postgres.replica", HealthStatus.Degraded);

            builder.Services.AddOpenTelemetry()
                .WithTracing(static tracing => tracing.AddSource("Npgsql"))
                .WithMetrics(static metrics => metrics.AddMeter("Npgsql"));
        }
    }
}
