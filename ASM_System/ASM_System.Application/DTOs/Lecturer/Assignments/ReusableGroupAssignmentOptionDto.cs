namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class ReusableGroupAssignmentOptionDto
{
    public long AssignmentId { get; set; }
    public string TemplateTitle { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int GroupCount { get; set; }
}
