namespace ASM_System.Application.DTOs.Admin.AssignmentTemplates;

public class AdminSubjectOptionDto
{
    public long SettingId { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
