using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;

namespace ASM_System.Web.Models.Lecturer;

public class LecturerAssignmentListViewModel
{
    public LecturerAssignmentFilterDto Filter { get; set; } = new();
    public List<AssignmentListRowViewModel> Items { get; set; } = new();
    public PaginationInfo Pagination { get; set; } = new();
    public List<LecturerClassOptionViewModel> Classes { get; set; } = new();
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
    public bool ShowPagination { get; set; }
    public string? SuccessMessage { get; set; }
    public string? InfoMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
