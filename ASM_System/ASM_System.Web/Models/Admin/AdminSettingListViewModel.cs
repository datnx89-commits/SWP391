using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Web.Models.Admin;

public class AdminSettingListViewModel
{
    public string? Type { get; set; }
    public string? Status { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public List<AdminSettingListItemDto> Items { get; set; } = new();
    public PaginationInfo Pagination { get; set; } = new();

    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public string? InfoMessage { get; set; }
}
