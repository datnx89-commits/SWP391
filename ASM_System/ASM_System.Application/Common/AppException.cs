using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Common;

public class AppException(
    int statusCode,
    string messageCode,
    string? message = null,
    List<ApiError>? errors = null) : Exception(message ?? Messages.Get(messageCode))
{
    public int StatusCode { get; } = statusCode;
    public string MessageCode { get; } = messageCode;
    public List<ApiError> Errors { get; } = errors ?? [];
}
