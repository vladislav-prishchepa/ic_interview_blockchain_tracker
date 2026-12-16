using JetBrains.Annotations;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace IC.Interview.BlockchainTracker.Service.ApiModels;

[PublicAPI]
public record ApiResponse<TErrorCode> : IApiResponse where TErrorCode : unmanaged, Enum, IConvertible
{
    [Required]
    [MemberNotNullWhen(false, nameof(Error))]
    [JsonPropertyOrder(-100)]
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [Required(AllowEmptyStrings = false)]
    [JsonPropertyOrder(-99)]
    [JsonPropertyName("trace_id")]
    public string TraceId { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyOrder(-98)]
    [JsonPropertyName("error")]
    public ApiError<TErrorCode>? Error { get; init; }
}

[PublicAPI]
public record ApiResponse<TErrorCode, TResult> : ApiResponse<TErrorCode> where TErrorCode : unmanaged, Enum, IConvertible
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonPropertyName("result")]
    public TResult? Result { get; init; }
}
