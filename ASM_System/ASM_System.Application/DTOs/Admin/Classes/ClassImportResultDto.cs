namespace ASM_System.Application.DTOs.Admin.Classes;

public class ClassImportResultDto
{
    public int TotalRows { get; set; }
    public int CreatedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<ClassImportRowErrorDto> RowErrors { get; set; } = new();
}
