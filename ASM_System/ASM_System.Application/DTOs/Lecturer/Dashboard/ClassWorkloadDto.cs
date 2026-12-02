namespace ASM_System.Application.DTOs.Lecturer.Dashboard;

public class ClassWorkloadDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public long SemesterId { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public int EnrolledCount { get; set; }
    public int MaxStudents { get; set; }
    public string Status { get; set; } = string.Empty;
}
