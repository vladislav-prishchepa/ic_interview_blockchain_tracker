using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using IC.Interview.BlockchainTracker.Service.Models;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

[PublicAPI]
public sealed record TrackNowApiRequest : IValidatableObject
{
    [Required]
    [JsonPropertyName("chain_id")]
    public required ChainId ChainId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ChainId == ChainId.Empty)
            yield return new("'chain_id' must be non-empty", [nameof(ChainId)]);
    }
}