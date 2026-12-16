using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using IC.Interview.BlockchainTracker.Service.Models;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;

[PublicAPI]
public sealed record BlockCypherEthereumBlockchainResponse : IBlockCypherResponse
{
    public static BlockchainType BlockchainType => BlockchainType.Ethereum;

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
    [JsonPropertyName("high_gas_price")]
    public BigInteger HighGasPrice { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("medium_gas_price")]
    public BigInteger MediumGasPrice { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("low_gas_price")]
    public BigInteger LowGasPrice { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("high_priority_fee")]
    public BigInteger HighPriorityFee { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("medium_priority_fee")]
    public BigInteger MediumFee { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("low_priority_fee")]
    public BigInteger LowPriorityFee { get; init; }

    [JsonConverter(typeof(BigIntegerNumberJsonConverter))]
    [JsonPropertyName("base_fee")]
    public BigInteger BaseFee { get; init; }

    [JsonPropertyName("last_fork_height")]
    public BlockHeight? LastForkHeight { get; init; }

    [JsonPropertyName("last_fork_hash")]
    public BlockHash? LastForkHash { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? AdditionalProperties { get; init; }
}
