namespace ASM_System.Application.DTOs.Lecturer.Classes;

public class ClassEnrolledStudentDto
{
    public long StudentId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string EnrollmentStatus { get; set; } = string.Empty;
    public DateTime EnrolledAt { get; set; }
}
