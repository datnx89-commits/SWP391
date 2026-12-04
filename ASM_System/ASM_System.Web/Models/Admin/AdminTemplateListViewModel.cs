using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Web.Models.Admin;

public class AdminTemplateListViewModel
{
    public long? SubjectId { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 8;

    public List<AdminSubjectOptionDto> Subjects { get; set; } = new();
    public List<AdminTemplateListItemDto> Items { get; set; } = new();
    public PaginationInfo Pagination { get; set; } = new();

    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
    public string? InfoMessage { get; set; }
}
