using System.Runtime.InteropServices;
using IC.Interview.BlockchainTracker.Infrastructure.AppVersion;
using IC.Interview.BlockchainTracker.Infrastructure.Options;
using IC.Interview.BlockchainTracker.Infrastructure.Swagger;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace IC.Interview.BlockchainTracker.Infrastructure;

public static class HostApplicationBuilderExtensions
{
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public void UsePlatform()
        {
            builder.Services
                .AddOptions<PlatformServiceOptions>()
                .BindConfiguration("Platform:Service")
                .Configure(options =>
                {
                    if (string.IsNullOrEmpty(options.Name))
                        options.Name = builder.Environment.ApplicationName;
                })
                .ValidateDataAnnotations()
                .ValidateOnStart();

            builder.ConfigureLogging();
            builder.ConfigureKestrel();
            builder.ConfigureOpenTelemetry();

            builder.Services.AddHealthChecks();

            builder.Services.AddAuthentication();
            builder.Services.AddAuthorization();

            builder.Services.AddCors(static options =>
            {
                // for demo purposes only
                options.AddDefaultPolicy(static policy => policy
                    .SetIsOriginAllowed(_ => true)
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .DisallowCredentials()
                    .Build());
            });
            builder.Services.AddControllers();
            builder.Services.ConfigurePlatformSwagger();

            builder.Services.AddSingleton<IApplicationVersionProvider, ApplicationVersionProvider>();
        }

        private void ConfigureLogging()
        {
            builder.Logging.ClearProviders();
            builder.Logging.AddJsonConsole(static o =>
            {
                o.IncludeScopes = true;
                o.UseUtcTimestamp = true;
                o.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.ffffffZ";
            });

            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                builder.Logging.AddEventLog();

            builder.Services.AddHttpLogging();
        }

        private void ConfigureKestrel()
        {
            builder.Services
                .AddOptions<PlatformPortsOptions>()
                .BindConfiguration("Platform:Ports")
                .ValidateDataAnnotations()
                .ValidateOnStart();
            builder.Services.AddOptions<KestrelServerOptions>().Configure<IOptions<PlatformPortsOptions>>(static (options, ports) =>
            {
                options.AddServerHeader = false;
                options.ListenAnyIP(ports.Value.ApplicationPort, static o => o.Protocols = HttpProtocols.Http1);
                options.ListenAnyIP(ports.Value.ManagementPort, static o => o.Protocols = HttpProtocols.Http1);
            });
        }

        private void ConfigureOpenTelemetry()
        {
            var telemetryBuilder = builder.Services.AddOpenTelemetry();

            telemetryBuilder
                .WithTracing(static tracing =>
                {
                    tracing.AddAspNetCoreInstrumentation(static options =>
                    {
                        options.Filter = static context => context.Connection.LocalPort == 5000;
                    });
                    tracing.AddHttpClientInstrumentation();
                    tracing.SetSampler<AlwaysOnSampler>();
                    tracing.AddSource("Application");
                })
                .WithMetrics(static metrics =>
                {
                    metrics.AddAspNetCoreInstrumentation();
                    metrics.AddHttpClientInstrumentation();
                    metrics.AddRuntimeInstrumentation();
                    metrics.AddProcessInstrumentation();
                    metrics.AddMeter("Application");
                    metrics.AddPrometheusExporter();
                });

            if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
                telemetryBuilder.UseOtlpExporter();

            // ToDo: remove instrument leak workaround for .NET 11 (see https://github.com/dotnet/runtime/issues/136418) after fix released
            builder.Services.ConfigureHttpClientDefaults(static b => b
                .SetHandlerLifetime(Timeout.InfiniteTimeSpan)
                .UseSocketsHttpHandler(static (h, _) => h.PooledConnectionLifetime = TimeSpan.FromMinutes(2)));
        }
    }
}
