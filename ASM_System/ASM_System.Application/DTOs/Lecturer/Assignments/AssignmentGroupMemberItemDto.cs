namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class AssignmentGroupMemberItemDto
{
    public long StudentId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
