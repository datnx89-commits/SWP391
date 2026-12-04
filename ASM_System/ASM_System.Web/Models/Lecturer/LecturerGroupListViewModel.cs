using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Groups;

namespace ASM_System.Web.Models.Lecturer;

public class LecturerGroupListViewModel
{
    public LecturerGroupFilterDto Filter { get; set; } = new();
    public List<GroupListRowViewModel> Items { get; set; } = new();
    public PaginationInfo Pagination { get; set; } = new();
    public List<LecturerClassOptionViewModel> Classes { get; set; } = new();
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
    public bool ShowPagination { get; set; }
    public string? SuccessMessage { get; set; }
    public string? InfoMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
