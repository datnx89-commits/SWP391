namespace ASM_System.Application.DTOs.Lecturer.Groups;

public class LecturerGroupListItemDto
{
    public long GroupId { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsMemberEditable { get; set; }
    public List<LinkedGroupAssignmentDto> LinkedAssignments { get; set; } = new();
}
