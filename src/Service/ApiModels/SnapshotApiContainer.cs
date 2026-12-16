using System.Text.Json.Serialization;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

public sealed record SnapshotApiContainer<TBlockCypherResponse> where TBlockCypherResponse : class, IBlockCypherResponse
{
    [JsonPropertyName("created_at")]
    public required DateTime? CreatedAt { get; init; }

    [JsonPropertyName("response")]
    public required TBlockCypherResponse Response { get; init; }
}
