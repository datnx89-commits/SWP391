namespace ASM_System.Application.DTOs.Lecturer.Classes;

public class LecturerClassFilterDto
{
    public string? Keyword { get; set; }
    public long? SemesterId { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
