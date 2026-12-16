using System.Text.Json.Serialization;
using JetBrains.Annotations;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

[PublicAPI]
[JsonConverter(typeof(JsonStringEnumConverter<ApiErrorCode>))]
public enum ApiErrorCode
{
    [JsonStringEnumMemberName("INTERNAL_ERROR")]
    InternalError,

    [JsonStringEnumMemberName("UNAUTHORIZED")]
    Unauthorized,

    [JsonStringEnumMemberName("BAD_REQUEST")]
    BadRequest
}
