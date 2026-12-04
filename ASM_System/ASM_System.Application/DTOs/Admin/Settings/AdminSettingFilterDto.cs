namespace ASM_System.Application.DTOs.Admin.Settings;

public class AdminSettingFilterDto
{
    public string? Type { get; set; }
    public string? Status { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
