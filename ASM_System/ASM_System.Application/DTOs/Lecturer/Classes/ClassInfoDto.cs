namespace ASM_System.Application.DTOs.Lecturer.Classes;

public class ClassInfoDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public string LecturerName { get; set; } = string.Empty;
    public int MaxStudents { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
