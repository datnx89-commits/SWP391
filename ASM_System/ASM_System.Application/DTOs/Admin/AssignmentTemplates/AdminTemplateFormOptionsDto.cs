namespace ASM_System.Application.DTOs.Admin.AssignmentTemplates;

public class AdminTemplateFormOptionsDto
{
    public List<AdminSubjectOptionDto> Subjects { get; set; } = new();
    public List<string> SubmissionTypes { get; set; } = new() { "GROUP", "INDIVIDUAL" };
}
