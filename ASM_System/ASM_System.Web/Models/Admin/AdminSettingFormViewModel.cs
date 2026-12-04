namespace ASM_System.Web.Models.Admin;

public class AdminSettingFormViewModel
{
    public long? SettingId { get; set; }
    public string Type { get; set; } = string.Empty;
    public string SettingKey { get; set; } = string.Empty;
    public string SettingCode { get; set; } = string.Empty;
    public string SettingValue { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;

    public string? ErrorMessage { get; set; }
    public bool IsEditMode => SettingId.HasValue && SettingId.Value > 0;
}
