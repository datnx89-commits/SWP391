namespace ASM_System.Application.DTOs.Lecturer.Students;

public class StudentImportResultDto
{
    public int TotalRows { get; set; }
    public int CreatedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<StudentImportRowErrorDto> RowErrors { get; set; } = new();
}
