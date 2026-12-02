using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Groups;

namespace ASM_System.Web.Models.Lecturer;

public class LecturerGroupDetailViewModel
{
    public bool HasData { get; set; }
    public long GroupId { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public string CreatedByTeacherName { get; set; } = string.Empty;
    public string CreatedAtText { get; set; } = string.Empty;
    public bool IsMemberEditable { get; set; }
    public long? SelectedAssignmentId { get; set; }
    public List<long> SelectedStudentIds { get; set; } = new();
    public List<GroupMemberDetailDto> Members { get; set; } = new();
    public List<LinkedGroupAssignmentDto> LinkedAssignments { get; set; } = new();
    public List<GroupMemberDetailDto> EligibleClassStudents { get; set; } = new();
    public List<ReusableGroupAssignmentOptionDto> ClassGroupAssignments { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
