namespace ASM_System.Application.DTOs.Lecturer.Groups;

public class CreateLecturerGroupRequestDto
{
    public long ClassId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public long? AssignmentId { get; set; }
    public List<long> StudentIds { get; set; } = new();
}
