namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class AssignmentSetupOptionsDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public List<AvailableAssignmentTemplateDto> Templates { get; set; } = new();
    public List<ReusableGroupAssignmentOptionDto> ReusableAssignments { get; set; } = new();
    public List<AssignmentGroupMemberItemDto> EnrolledStudents { get; set; } = new();
}
