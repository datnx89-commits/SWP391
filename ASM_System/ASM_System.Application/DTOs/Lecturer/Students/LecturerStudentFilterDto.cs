namespace ASM_System.Application.DTOs.Lecturer.Students;

public class LecturerStudentFilterDto
{
    public long? ClassId { get; set; }
    public string? Keyword { get; set; }
    public string? EnrollmentStatus { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
