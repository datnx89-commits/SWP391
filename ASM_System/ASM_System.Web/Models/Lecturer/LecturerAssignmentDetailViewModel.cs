using ASM_System.Application.DTOs.Lecturer.Assignments;

namespace ASM_System.Web.Models.Lecturer;

public class LecturerAssignmentDetailViewModel
{
    public bool HasData { get; set; }
    public long AssignmentId { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string OpenAtInput { get; set; } = string.Empty;
    public string DueAtInput { get; set; } = string.Empty;
    public string OpenAtText { get; set; } = string.Empty;
    public string DueAtText { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusBadgeClass { get; set; } = string.Empty;
    public bool IsGroupMemberEditable { get; set; }
    public AssignmentTemplateInfoDto Template { get; set; } = new();
    public List<AssignmentGroupItemDto> Groups { get; set; } = new();
    public List<AssignmentGroupMemberItemDto> UnassignedStudents { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
