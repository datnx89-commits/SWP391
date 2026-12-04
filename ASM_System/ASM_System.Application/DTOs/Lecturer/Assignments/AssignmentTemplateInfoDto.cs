namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class AssignmentTemplateInfoDto
{
    public long TemplateId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public string SubmissionType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
