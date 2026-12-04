namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class AssignmentGroupItemDto
{
    public long GroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public List<AssignmentGroupMemberItemDto> Members { get; set; } = new();
}
