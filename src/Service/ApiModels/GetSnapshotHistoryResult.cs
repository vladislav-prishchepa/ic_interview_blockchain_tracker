using System.Text.Json.Serialization;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

[PublicAPI]
public sealed record GetSnapshotHistoryResult<TBlockCypherResponse> where TBlockCypherResponse : class, IBlockCypherResponse
{
    [JsonPropertyName("history")]
    public required IAsyncEnumerable<SnapshotApiContainer<TBlockCypherResponse>> History { get; init; }
}
