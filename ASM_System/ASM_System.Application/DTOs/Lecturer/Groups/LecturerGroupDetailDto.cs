using ASM_System.Application.DTOs.Lecturer.Assignments;

namespace ASM_System.Application.DTOs.Lecturer.Groups;

public class LecturerGroupDetailDto
{
    public long GroupId { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string CreatedByTeacherName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsMemberEditable { get; set; }
    public List<GroupMemberDetailDto> Members { get; set; } = new();
    public List<LinkedGroupAssignmentDto> LinkedAssignments { get; set; } = new();
    public List<GroupMemberDetailDto> EligibleClassStudents { get; set; } = new();
    public List<ReusableGroupAssignmentOptionDto> ClassGroupAssignments { get; set; } = new();
}
