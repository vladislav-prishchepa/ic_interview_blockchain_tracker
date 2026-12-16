using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json.Serialization;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Infrastructure.HealthChecks;

[PublicAPI]
public sealed class HealthCheckReport
{
    [JsonPropertyName("report_timestamp")]
    public DateTime Timestamp { get; internal set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonPropertyName("status")]
    public HealthStatus Status { get; internal set; }

    [JsonPropertyName("total_duration_ms")]
    public double TotalDurationMs { get; internal set; }

    [JsonPropertyName("checks")]
    public IReadOnlyDictionary<string, HealthCheckReportItem> Checks { get; internal set; } = EmptyChecks;

    private static readonly Dictionary<string, HealthCheckReportItem> EmptyChecks = new();

    internal static HealthCheckReport Create(HealthReport report, DateTime timestamp)
    {
        var result = new HealthCheckReport
        {
            Timestamp = timestamp,
            Status = report.Status,
            TotalDurationMs = RoundDuration(report.TotalDuration.TotalMilliseconds)
        };

        if (report.Entries.Count > 0)
        {
            result.Checks = report.Entries.ToDictionary(static pair => pair.Key, static pair => new HealthCheckReportItem
            {
                Status = pair.Value.Status,
                DurationMs = RoundDuration(pair.Value.Duration.TotalMilliseconds),
                Details = pair.Value.Description,
                Data = pair.Value.Data
            });
        }

        return result;

        static double RoundDuration(double duration) => Math.Round(duration, 3, MidpointRounding.AwayFromZero);
    }
}
