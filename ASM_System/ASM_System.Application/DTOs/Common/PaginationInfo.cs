namespace ASM_System.Application.DTOs.Common;

public class PaginationInfo
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public long TotalItems { get; set; }
    public int TotalPages { get; set; }

    public static PaginationInfo Create(int page, int pageSize, long totalItems) =>
        new()
        {
            Page = page,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)pageSize)
        };
}

public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public PaginationInfo Pagination { get; set; } = new();
}

public class UserAccessResult
{
    public bool IsAuthorized { get; private set; }
    public long UserId { get; private set; }
    public int StatusCode { get; private set; }
    public string MessageCode { get; private set; } = string.Empty;
    public string Message { get; private set; } = string.Empty;

    public static UserAccessResult Allowed(long userId) =>
        new() { IsAuthorized = true, UserId = userId, StatusCode = 200 };

    public static UserAccessResult Denied(int statusCode, string messageCode, string message) =>
        new() { IsAuthorized = false, StatusCode = statusCode, MessageCode = messageCode, Message = message };
}
