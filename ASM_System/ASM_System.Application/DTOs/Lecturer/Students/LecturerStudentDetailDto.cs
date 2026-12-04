namespace ASM_System.Application.DTOs.Lecturer.Students;

public class LecturerStudentDetailDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public long StudentId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? Gender { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Address { get; set; }
    public string? Bio { get; set; }
    public string AccountStatus { get; set; } = string.Empty;
    public string EnrollmentStatus { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
}
