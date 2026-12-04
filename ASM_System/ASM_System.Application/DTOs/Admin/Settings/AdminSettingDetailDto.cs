namespace ASM_System.Application.DTOs.Admin.Settings;

public class AdminSettingDetailDto
{
    public long SettingId { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string SettingCode { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string TypeCode { get; set; } = string.Empty;
    public string TypeLabel { get; set; } = string.Empty;
    public string ValueType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
