using IC.Interview.BlockchainTracker.Service.ApiModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace IC.Interview.BlockchainTracker.Service.Controllers;

public sealed class ApiActionResult : ApiActionResult<ApiErrorCode>
{
    private ApiActionResult()
    {
    }

    public static ApiActionResult Ok { get; } = new()
    {
        Value = new()
        {
            Success = true
        }
    };

    public static ApiActionResult Error(ApiError<ApiErrorCode> error) => new()
    {
        Value = new()
        {
            Success = false,
            Error = error
        }
    };
}

public class ApiActionResult<TErrorCode> : IApiActionResult, IConvertToActionResult where TErrorCode : unmanaged, Enum, IConvertible
{
    protected ApiActionResult()
    {
    }
    public ApiActionResult(ApiError<TErrorCode> error) => Value = new()
    {
        Success = false,
        Error = error
    };
    public ApiActionResult(IActionResult result) => Result = result;

    public IActionResult? Result { get; }
    public ApiResponse<TErrorCode>? Value { get; protected init; }

    public IActionResult Convert()
    {
        if (Result is not null)
            return Result;

        return new ObjectResult(Value)
        {
            DeclaredType = typeof(ApiResponse<TErrorCode>),
            StatusCode = StatusCodes.Status200OK
        };
    }

#pragma warning disable CA2225 // Operator overloads have named alternates
    public static implicit operator ApiActionResult<TErrorCode>(ApiError<TErrorCode> error) => new(error);
    public static implicit operator ApiActionResult<TErrorCode>(ApiActionResult result) => new(result.Convert());
#pragma warning restore CA2225 // Operator overloads have named alternates
    public Task ExecuteResultAsync(ActionContext context)
    {
        var result = Result ?? new ObjectResult(Value)
        {
            DeclaredType = typeof(ApiResponse<TErrorCode>),
            StatusCode = StatusCodes.Status200OK
        };
        return result.ExecuteResultAsync(context);
    }
}

public sealed class ApiActionResult<TErrorCode, TResult> : IConvertToActionResult where TErrorCode : unmanaged, Enum, IConvertible
{
    public ApiActionResult(ApiError<TErrorCode> error) => Value = new()
    {
        Success = false,
        Error = error
    };
    public ApiActionResult(TResult result) => Value = new()
    {
        Success = true,
        Result = result
    };
    public ApiActionResult(IActionResult result) => Result = result;

    public IActionResult? Result { get; }
    public ApiResponse<TErrorCode, TResult>? Value { get; }

    public IActionResult Convert()
    {
        if (Result is not null)
            return Result;

        return new ObjectResult(Value)
        {
            DeclaredType = typeof(ApiResponse<TErrorCode, TResult>),
            StatusCode = StatusCodes.Status200OK
        };
    }

#pragma warning disable CA2225
    public static implicit operator ApiActionResult<TErrorCode, TResult>(TResult result) => new(result);
    public static implicit operator ApiActionResult<TErrorCode, TResult>(ApiError<TErrorCode> error) => new(error);
    public static implicit operator ApiActionResult<TErrorCode, TResult>(ApiActionResult result) => new(result.Convert());
#pragma warning restore CA2225
}

internal interface IApiActionResult
{
}