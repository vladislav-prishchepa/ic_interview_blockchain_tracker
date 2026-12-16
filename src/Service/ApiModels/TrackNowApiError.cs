using System.Text.Json.Serialization;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

[PublicAPI]
[JsonConverter(typeof(JsonStringEnumConverter<TrackNowApiError>))]
public enum TrackNowApiError
{
    [JsonStringEnumMemberName("INTERNAL_ERROR")]
    InternalError,

    [JsonStringEnumMemberName("UNAUTHORIZED")]
    Unauthorized,

    [JsonStringEnumMemberName("BAD_REQUEST")]
    BadRequest,

    [JsonStringEnumMemberName("UNSUPPORTED_CHAIN")]
    UnsupportedChain,

    [JsonStringEnumMemberName("BUSY")]
    Busy
}
