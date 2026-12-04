namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class DraftGroupMemberAssignmentDto
{
    public long GroupId { get; set; }
    public List<long> StudentIds { get; set; } = new();
}
