namespace ASM_System.Application.DTOs.Lecturer.Students;

public class UpdateStudentEnrollmentRequestDto
{
    public long TargetClassId { get; set; }
    public string EnrollmentStatus { get; set; } = string.Empty;
}
