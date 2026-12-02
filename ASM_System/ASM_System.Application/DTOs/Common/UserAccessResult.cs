namespace ASM_System.Application.DTOs.Common;

public class UserAccessResult
{
    public bool IsAuthorized { get; set; }
    public long UserId { get; set; }
    public int StatusCode { get; set; }
    public string MessageCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;

    public static UserAccessResult Allowed(long userId) => new()
    {
        IsAuthorized = true,
        UserId = userId,
        StatusCode = 200
    };

    public static UserAccessResult Denied(int statusCode, string messageCode, string message) => new()
    {
        IsAuthorized = false,
        StatusCode = statusCode,
        MessageCode = messageCode,
        Message = message
    };
}
