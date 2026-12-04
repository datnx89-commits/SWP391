using ASM_System.Application.DTOs.Admin.Classes;

namespace ASM_System.Web.Models.Admin;

public class AdminClassFormViewModel
{
    public long? ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public long SubjectId { get; set; }
    public long SemesterId { get; set; }
    public long TeacherId { get; set; }
    public int MaxStudents { get; set; } = 30;
    public string Status { get; set; } = "ACTIVE";

    public int EnrolledCount { get; set; }
    public int AssignmentCount { get; set; }
    public int GroupCount { get; set; }

    public List<AdminClassOptionItemDto> Subjects { get; set; } = new();
    public List<AdminClassOptionItemDto> Semesters { get; set; } = new();
    public List<AdminClassOptionItemDto> Lecturers { get; set; } = new();
    public List<string> Statuses { get; set; } = new() { "ACTIVE", "COMPLETED", "CANCELLED" };

    public string? ErrorMessage { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
    public bool IsEditMode => ClassId.HasValue && ClassId.Value > 0;
}
