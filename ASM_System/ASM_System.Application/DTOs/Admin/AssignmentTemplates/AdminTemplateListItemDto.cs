namespace ASM_System.Application.DTOs.Admin.AssignmentTemplates;

public class AdminTemplateListItemDto
{
    public long TemplateId { get; set; }
    public long SubjectId { get; set; }
    public string SubjectKey { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public string SubmissionType { get; set; } = string.Empty;
    public long CreatedByUserId { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public int AssignmentUsageCount { get; set; }
    public bool CanDelete { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
