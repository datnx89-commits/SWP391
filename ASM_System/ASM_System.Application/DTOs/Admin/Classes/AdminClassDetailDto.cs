namespace ASM_System.Application.DTOs.Admin.Classes;

public class AdminClassDetailDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public long SubjectId { get; set; }
    public string SubjectKey { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public long SemesterId { get; set; }
    public string SemesterKey { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public long TeacherId { get; set; }
    public string LecturerName { get; set; } = string.Empty;
    public string LecturerEmail { get; set; } = string.Empty;
    public int EnrolledCount { get; set; }
    public int AssignmentCount { get; set; }
    public int GroupCount { get; set; }
    public int MaxStudents { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
