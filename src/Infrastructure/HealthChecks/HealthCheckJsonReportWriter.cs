using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;

namespace IC.Interview.BlockchainTracker.Infrastructure.HealthChecks;

internal static class HealthCheckJsonReportWriter
{
    public static Task WriteReportAsync(HttpContext httpContext, HealthReport report)
    {
        httpContext.Response.ContentType = "application/json";

        var result = new HealthCheckReport
        {
            Status = report.Status,
            TotalDurationMs = RoundDuration(report.TotalDuration.TotalMilliseconds),
            Timestamp = httpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime
        };

        if (report.Entries.Count > 0)
        {
            result.Checks = report.Entries.ToDictionary(static pair => pair.Key, static pair => new HealthCheckReportItem
            {
                Status = pair.Value.Status,
                DurationMs = RoundDuration(pair.Value.Duration.TotalMilliseconds),
                Details = pair.Value.Description,
                Data = pair.Value.Data,
                Exception = pair.Value.Exception?.ToString()
            });
        }

        return JsonSerializer.SerializeAsync(
            httpContext.Response.Body,
            result,
            SerializerOptions,
            httpContext.RequestAborted);
    }

    private static double RoundDuration(double duration) => Math.Round(duration, 3, MidpointRounding.AwayFromZero);

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };
}
