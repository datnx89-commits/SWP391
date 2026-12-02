namespace ASM_System.Application.DTOs.Lecturer.Groups;

public class LecturerGroupFilterDto
{
    public long? ClassId { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
