namespace ASM_System.Application.DTOs.Common;

public class PaginationInfo
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalItems { get; set; }
    public int TotalPages { get; set; }

    public static PaginationInfo Create(int page, int pageSize, long totalItems) =>
        new()
        {
            Page = page,
            PageSize = pageSize,
            TotalItems = (int)totalItems,
            TotalPages = totalItems == 0 ? 0 : (int)Math.Ceiling(totalItems / (double)pageSize)
        };
}
