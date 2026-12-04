namespace ASM_System.Application.DTOs.Admin.Classes;

public class AdminClassFilterDto
{
    public string? Keyword { get; set; }
    public long? SubjectId { get; set; }
    public long? SemesterId { get; set; }
    public long? LecturerId { get; set; }
    public string? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
