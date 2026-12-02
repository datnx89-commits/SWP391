namespace ASM_System.Application.DTOs.Lecturer.Students;

public class AddStudentsToClassRequestDto
{
    public List<long> StudentIds { get; set; } = new();
    public string EnrollmentStatus { get; set; } = "ENROLLED";
}
