using IC.Interview.BlockchainTracker.Infrastructure.AppVersion;
using IC.Interview.BlockchainTracker.Infrastructure.HealthChecks;
using IC.Interview.BlockchainTracker.Infrastructure.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace IC.Interview.BlockchainTracker.Infrastructure;

public static class ApplicationExtensions
{
    extension(WebApplication application)
    {
        public void ConfigureApplicationEndpoints(Action<IEndpointRouteBuilder> endpointConfiguration)
        {
            application.MapWhen(
                static context => context.Connection.LocalPort == GetPlatformPorts(context).ApplicationPort,
                pipeline =>
                {
                    pipeline.UseRouting();
                    pipeline.UseCors();
                    pipeline.UseHttpLogging();
                    pipeline.UseAuthentication();
                    pipeline.UseAuthorization();
                    pipeline.UseEndpoints(endpointConfiguration);
                });

            application.MapWhen(
                static context => context.Connection.LocalPort == GetPlatformPorts(context).ManagementPort,
                static pipeline =>
                {
                    pipeline.UseRouting();
                    pipeline.UseEndpoints(static endpoints =>
                    {
                        endpoints.MapGet("/", (IApplicationVersionProvider appVersion) => $"Management interface, app version {appVersion.Version} (commit {appVersion.Commit} at {appVersion.CommitDate})");
                        endpoints.MapPrometheusScrapingEndpoint("/metrics");
                        endpoints.MapHealthChecks(
                            "/health",
                            new()
                            {
                                AllowCachingResponses = false,
                                ResponseWriter = HealthCheckJsonReportWriter.WriteReportAsync
                            });
                        endpoints.MapKubernetesProbes();
                        endpoints.MapSwagger(setupAction: options =>
                        {
                            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_2;
                        });
                        endpoints.MapSwaggerUI();
                    });
                });

            return;

            static PlatformPortsOptions GetPlatformPorts(HttpContext httpContext) => httpContext.RequestServices
                .GetRequiredService<IOptions<PlatformPortsOptions>>().Value;
        }
    }
}
