namespace ASM_System.Application.DTOs.Admin.Settings;

public class CreateSettingRequestDto
{
    public string Type { get; set; } = string.Empty;
    public string SettingCode { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string? Description { get; set; }
}
