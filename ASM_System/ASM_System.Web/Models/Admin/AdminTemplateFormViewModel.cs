using ASM_System.Application.DTOs.Admin.AssignmentTemplates;

namespace ASM_System.Web.Models.Admin;

public class AdminTemplateFormViewModel
{
    public long? TemplateId { get; set; }
    public long SubjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? Weight { get; set; }
    public string SubmissionType { get; set; } = "GROUP";

    public string? CreatedByName { get; set; }
    public int AssignmentUsageCount { get; set; }

    public List<AdminSubjectOptionDto> Subjects { get; set; } = new();
    public List<string> SubmissionTypes { get; set; } = new() { "GROUP", "INDIVIDUAL" };

    public string? ErrorMessage { get; set; }
    public List<string> ValidationErrors { get; set; } = new();
    public bool IsEditMode => TemplateId.HasValue && TemplateId.Value > 0;
}
