using System.Text.Json.Serialization;

namespace IC.Interview.BlockchainTracker.Service.Models;

public enum BlockchainType
{
    [JsonStringEnumMemberName("ETHEREUM")]
    Ethereum = 1,

    [JsonStringEnumMemberName("BITCOIN")]
    Bitcoin,

    [JsonStringEnumMemberName("LITECOIN")]
    Litecoin,
    
    [JsonStringEnumMemberName("DASH")]
    Dash
}
