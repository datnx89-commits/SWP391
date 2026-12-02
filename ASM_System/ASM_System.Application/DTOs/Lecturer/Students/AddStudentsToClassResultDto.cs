namespace ASM_System.Application.DTOs.Lecturer.Students;

public class AddStudentsToClassResultDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public int AddedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<long> AddedStudentIds { get; set; } = new();
}
