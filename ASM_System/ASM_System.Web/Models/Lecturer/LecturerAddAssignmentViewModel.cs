using ASM_System.Application.DTOs.Lecturer.Assignments;

namespace ASM_System.Web.Models.Lecturer;

public class LecturerAddAssignmentViewModel
{
    public long? ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public long? TemplateId { get; set; }
    public string OpenAtInput { get; set; } = string.Empty;
    public string DueAtInput { get; set; } = string.Empty;
    public string Status { get; set; } = "DRAFT";
    public string GroupMode { get; set; } = "AUTO_ORDERED";
    public long? ReuseAssignmentId { get; set; }
    public int? NumberOfGroups { get; set; } = 2;
    public List<LecturerClassOptionViewModel> Classes { get; set; } = new();
    public List<AvailableAssignmentTemplateDto> Templates { get; set; } = new();
    public List<ReusableGroupAssignmentOptionDto> ReusableAssignments { get; set; } = new();
    public List<AssignmentGroupMemberItemDto> EnrolledStudents { get; set; } = new();
    public List<ManualGroupCreateDto> ManualGroups { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
