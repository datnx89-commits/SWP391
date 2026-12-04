namespace ASM_System.Application.DTOs.Admin.AssignmentTemplates;

public class CreateAssignmentTemplateRequestDto
{
    public long SubjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Weight { get; set; }
    public string SubmissionType { get; set; } = string.Empty;
}
