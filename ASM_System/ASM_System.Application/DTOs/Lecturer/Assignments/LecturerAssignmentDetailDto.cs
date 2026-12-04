namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class LecturerAssignmentDetailDto
{
    public long AssignmentId { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public DateTime OpenAt { get; set; }
    public DateTime DueAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool IsGroupMemberEditable { get; set; }
    public AssignmentTemplateInfoDto Template { get; set; } = new();
    public List<AssignmentGroupItemDto> Groups { get; set; } = new();
    public List<AssignmentGroupMemberItemDto> UnassignedStudents { get; set; } = new();
}
