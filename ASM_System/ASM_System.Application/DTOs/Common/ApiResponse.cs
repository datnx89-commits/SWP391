namespace ASM_System.Application.DTOs.Common;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public int StatusCode { get; set; }
    public string MessageCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public List<string> Errors { get; set; } = new();

    public static ApiResponse<T> Ok(T? data, string messageCode, string message, int statusCode = 200)
    {
        return new ApiResponse<T>
        {
            Success = true,
            StatusCode = statusCode,
            MessageCode = messageCode,
            Message = message,
            Data = data,
            Errors = new List<string>()
        };
    }

    public static ApiResponse<T> Fail(int statusCode, string messageCode, string message, List<string>? errors = null)
            Data = data
        };
    }

    public static ApiResponse<T> Fail(int statusCode, string messageCode, string message)
    {
        return new ApiResponse<T>
        {
            Success = false,
            StatusCode = statusCode,
            MessageCode = messageCode,
            Message = message,
            Data = default,
            Errors = errors ?? new List<string>()
            Data = default
        };
    }
}
