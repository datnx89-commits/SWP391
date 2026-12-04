namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class UpdateAssignmentRequestDto
{
    public DateTime OpenAt { get; set; }
    public DateTime DueAt { get; set; }
    public string Status { get; set; } = string.Empty;
}
