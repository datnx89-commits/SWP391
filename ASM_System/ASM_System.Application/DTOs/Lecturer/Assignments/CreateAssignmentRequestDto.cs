namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class CreateAssignmentRequestDto
{
    public long ClassId { get; set; }
    public long TemplateId { get; set; }
    public DateTime OpenAt { get; set; }
    public DateTime DueAt { get; set; }
    public string Status { get; set; } = "DRAFT";
    public AssignmentGroupConfigDto? GroupConfig { get; set; }
}
