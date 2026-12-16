using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IC.Interview.BlockchainTracker.Service.Models;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

[PublicAPI]
public sealed record GetSnapshotHistoryRequest : IValidatableObject
{
    public const int DefaultCount = 10;

    [JsonPropertyName("chain_id")]
    public required ChainId ChainId { get; init; }

    [JsonPropertyName("newest_snapshot_timestamp")]
    public DateTime? NewestSnapshotTimestamp { get; init; }

    [JsonPropertyName("count")]
    public int? Count { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ChainId == ChainId.Empty)
            yield return new("'chain_id' must be non-empty string,", [nameof(ChainId)]);

        if (Count is > 1000 or <= 0)
        {
            yield return new(
                "'count' must be either null or a number between 1 and 10000.",
                [nameof(Count)]);
        }
    }
}
