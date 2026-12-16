using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

public sealed record TrackNowApiResult<TBlockCypherResponse> where TBlockCypherResponse : class
{
    [Required]
    [JsonPropertyName("snapshot_requested_at")]
    public required DateTime SnapshotRequestedAt { get; init; }

    [Required]
    [JsonPropertyName("blockcypher_response")]
    public required TBlockCypherResponse BlockCypherResponse { get; init; }
}
