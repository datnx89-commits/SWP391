namespace ASM_System.Application.DTOs.Lecturer.Classes;

public class LecturerClassListItemDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public long SubjectId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public long SemesterId { get; set; }
    public string SemesterName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int MaxStudents { get; set; }
    public string Status { get; set; } = string.Empty;
}
