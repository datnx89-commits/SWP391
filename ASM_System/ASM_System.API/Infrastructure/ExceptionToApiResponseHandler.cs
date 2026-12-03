using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using Microsoft.AspNetCore.Diagnostics;

namespace ASM_System.API.Infrastructure;

public class ExceptionToApiResponseHandler(ILogger<ExceptionToApiResponseHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        int statusCode;
        string code;
        string message;
        List<ApiError> errors;

        if (exception is AppException appEx)
        {
            statusCode = appEx.StatusCode;
            code = appEx.MessageCode;
            message = appEx.Message;
            errors = appEx.Errors;
        }
        else if (exception is BadHttpRequestException badReq && badReq.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            statusCode = StatusCodes.Status413PayloadTooLarge;
            code = Messages.SubFileTooLarge;
            message = Messages.Get(Messages.SubFileTooLarge);
            errors = [];
        }
        else
        {
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
            statusCode = StatusCodes.Status500InternalServerError;
            code = Messages.SysError;
            message = Messages.Get(Messages.SysError);
            errors = [];
        }

        httpContext.Response.StatusCode = statusCode;
        await httpContext.Response.WriteAsJsonAsync(
            ApiResponse<object?>.Fail(statusCode, code, message, errors),
            cancellationToken);
        return true;
    }
}
