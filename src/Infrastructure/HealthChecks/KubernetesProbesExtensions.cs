using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;

namespace IC.Interview.BlockchainTracker.Infrastructure.HealthChecks;

internal static class KubernetesProbesExtensions
{
    extension(IEndpointRouteBuilder endpoints)
    {
        public void MapKubernetesProbes()
        {
            var probes = endpoints.MapGroup("/k8s");

            probes.MapGet(
                "/liveness",
                () => Results.StatusCode(StatusCodes.Status200OK));
            probes.MapGet(
                "/readiness",
                async (HealthCheckService healthChecks, CancellationToken cancellationToken) =>
                {
                    var report = await healthChecks.CheckHealthAsync(cancellationToken);
                    return Results.StatusCode(report.Status is HealthStatus.Unhealthy
                        ? StatusCodes.Status503ServiceUnavailable
                        : StatusCodes.Status200OK);
                });
            probes.MapGet(
                "/startup",
                (IHostApplicationLifetime applicationLifetime) =>
                    Results.StatusCode(applicationLifetime.ApplicationStarted.IsCancellationRequested
                        ? StatusCodes.Status200OK
                        : StatusCodes.Status503ServiceUnavailable));
        }
    }
}
