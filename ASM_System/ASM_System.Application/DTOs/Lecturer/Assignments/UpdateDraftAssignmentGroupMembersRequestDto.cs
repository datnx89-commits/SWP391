namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class UpdateDraftAssignmentGroupMembersRequestDto
{
    public List<DraftGroupMemberAssignmentDto> GroupAssignments { get; set; } = new();
}
