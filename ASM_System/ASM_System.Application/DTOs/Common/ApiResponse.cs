namespace ASM_System.Application.DTOs.Common;

public record ApiError(string? Field, string Message);

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public string MessageCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<ApiError> Errors { get; set; } = [];

    public static ApiResponse<T> Ok(T? data, string messageCode, string message, int statusCode = 200) =>
        new()
        {
            Success = true,
            StatusCode = statusCode,
            MessageCode = messageCode,
            Message = message,
            Data = data,
            Errors = []
        };

    public static ApiResponse<T> Fail(
        int statusCode,
        string messageCode,
        string message,
        List<ApiError>? errors = null) =>
        new()
        {
            Success = false,
            StatusCode = statusCode,
            MessageCode = messageCode,
            Message = message,
            Data = default,
            Errors = errors ?? []
        };
}
