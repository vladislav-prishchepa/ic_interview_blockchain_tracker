using IC.Interview.BlockchainTracker.Service.ApiModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Diagnostics;

namespace IC.Interview.BlockchainTracker.Service.Controllers;

public sealed class ServiceApiFilter :
    IExceptionFilter,
    IAlwaysRunResultFilter,
    IActionFilter
{
    private readonly ILogger<ServiceApiFilter> _logger;

    public ServiceApiFilter(ILogger<ServiceApiFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(ExceptionContext context)
    {
        _logger.LogError(context.Exception, "Unexpected error during action execution");

        context.Result = ApiActionResult
            .Error(new()
            {
                Code = ApiErrorCode.InternalError,
                Details = "an error occurred during API call processing, please try again or contact support"
            })
            .Convert();
        context.ExceptionHandled = true;
    }

    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is BadRequestObjectResult badRequest)
        {
            context.Result = ApiActionResult
                .Error(new()
                {
                    Code = ApiErrorCode.BadRequest,
                    Details = badRequest is { Value: ValidationProblemDetails { Errors.Count: > 0 } problemDetails }
                        ? string.Join(' ', problemDetails.Errors.SelectMany(p => p.Value))
                        : "request parameters validation failed"
                })
                .Convert();
        }
        else if (context.Result is ObjectResult { Value: ProblemDetails problems })
        {
            context.Result = ApiActionResult
                .Error(new()
                {
                    Code = ApiErrorCode.BadRequest,
                    Details = string.IsNullOrEmpty(problems.Detail)
                        ? "request parameters validation failed"
                        : problems.Detail
                })
                .Convert();
        }

        if (context.Result is not ObjectResult { Value: IApiResponse })
        {
            _logger.LogError("Invalid action result type: {ResultType}", context.Result.GetType());
            context.Result = ApiActionResult
                .Error(new()
                {
                    Code = ApiErrorCode.InternalError,
                    Details = "an error occurred during API call processing, please try again or contact support"
                })
                .Convert();
        }

        if (context.Result is ObjectResult { Value: IApiResponse response })
        {
            response.TraceId = Activity.Current?.TraceId.ToHexString() ?? context.HttpContext.TraceIdentifier;
        }
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    public void OnActionExecuting(ActionExecutingContext context)
    {
    }

    public void OnActionExecuted(ActionExecutedContext context)
    {
    }
}
