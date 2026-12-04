using ASM_System.Application.DTOs.Admin.Classes;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Web.Models.Admin;

public class AdminClassListViewModel
{
    public string? Keyword { get; set; }
    public long? SubjectId { get; set; }
    public long? SemesterId { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public List<AdminClassOptionItemDto> Subjects { get; set; } = new();
    public List<AdminClassOptionItemDto> Semesters { get; set; } = new();
    public List<AdminClassListItemDto> Items { get; set; } = new();
    public PaginationInfo Pagination { get; set; } = new();

    public ClassImportResultDto? ImportResult { get; set; }

    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public string? InfoMessage { get; set; }
}
