using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text.Json.Serialization;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Infrastructure.HealthChecks;

[PublicAPI]
public sealed class HealthCheckReportItem
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonPropertyName("status")]
    public HealthStatus Status { get; init; }

    [JsonPropertyName("details")]
    public string? Details { get; init; }

    [JsonPropertyName("duration_ms")]
    public double DurationMs { get; init; }

    [JsonPropertyName("data")]
    public IReadOnlyDictionary<string, object>? Data { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("exception")]
    public string? Exception { get; init; }
}
