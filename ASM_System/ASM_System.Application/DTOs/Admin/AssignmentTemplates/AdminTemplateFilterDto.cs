namespace ASM_System.Application.DTOs.Admin.AssignmentTemplates;

public class AdminTemplateFilterDto
{
    public long? SubjectId { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 8;
}
