using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using IC.Interview.BlockchainTracker.Service.Models;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;

[PublicAPI]
public sealed record BlockCypherLitecoinBlockchainResponse : IBlockCypherResponse
{
    public static BlockchainType BlockchainType => BlockchainType.Litecoin;

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("height")]
    public required BlockHeight Height { get; init; }

    [JsonPropertyName("hash")]
    public required BlockHash Hash { get; init; }

    [JsonPropertyName("time")]
    public required DateTime Time { get; init; }

    [JsonPropertyName("latest_url")]
    public required Uri LatestUrl { get; init; }

    [JsonPropertyName("previous_hash")]
    public required BlockHash PreviousHash { get; init; }

    [JsonPropertyName("previous_url")]
    public required Uri PreviousUrl { get; init; }

    [JsonPropertyName("unconfirmed_count")]
    public required long UnconfirmedCount { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("high_fee_per_kb")]
    public BigInteger HighFeePerKb { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("medium_fee_per_kb")]
    public BigInteger MediumFeePerKb { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("low_fee_per_kb")]
    public BigInteger LowFeePerKb { get; init; }

    [JsonPropertyName("last_fork_height")]
    public BlockHeight? LastForkHeight { get; init; }

    [JsonPropertyName("last_fork_hash")]
    public BlockHash? LastForkHash { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
