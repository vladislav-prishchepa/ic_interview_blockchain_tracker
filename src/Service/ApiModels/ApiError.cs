using JetBrains.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

[PublicAPI]
public sealed record ApiError<TErrorCode> where TErrorCode : unmanaged, Enum, IConvertible
{
    [Required]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    [JsonPropertyName("code")]
    public required TErrorCode Code { get; init; }

    [Required(AllowEmptyStrings = false)]
    [JsonPropertyName("details")]
    public required string Details { get; init; }
}
