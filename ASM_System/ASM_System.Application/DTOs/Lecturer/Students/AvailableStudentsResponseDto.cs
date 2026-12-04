namespace ASM_System.Application.DTOs.Lecturer.Students;

public class AvailableStudentsResponseDto
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public int CurrentEnrolledCount { get; set; }
    public int MaxStudents { get; set; }
    public int AvailableSeats { get; set; }
    public int AvailableCount { get; set; }
    public List<AvailableStudentItemDto> Students { get; set; } = new();
}
