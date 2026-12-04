using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Classes;

namespace ASM_System.Web.Models.Lecturer;

public class LecturerClassListViewModel
{
    public LecturerClassFilterDto Filter { get; set; } = new();
    public List<ClassListRowViewModel> Items { get; set; } = new();
    public PaginationInfo Pagination { get; set; } = new();
    public List<SemesterOptionViewModel> Semesters { get; set; } = new();
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
    public bool ShowPagination { get; set; }
    public string? InfoMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
