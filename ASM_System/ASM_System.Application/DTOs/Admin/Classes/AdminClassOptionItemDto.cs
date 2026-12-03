namespace ASM_System.Application.DTOs.Admin.Classes;

public class AdminClassOptionItemDto
{
    public long Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Extra { get; set; }
    public bool IsActive { get; set; } = true;
}
