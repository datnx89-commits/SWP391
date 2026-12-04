namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class LecturerAssignmentFilterDto
{
    public long? ClassId { get; set; }
    public string? Status { get; set; }
    public DateTime? DueFrom { get; set; }
    public DateTime? DueTo { get; set; }
    public string? Keyword { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
