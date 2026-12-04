using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Groups;

namespace ASM_System.Web.Models.Lecturer;

public class LecturerAddGroupViewModel
{
    public long? ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string GroupName { get; set; } = string.Empty;
    public long? AssignmentId { get; set; }
    public List<long> SelectedStudentIds { get; set; } = new();
    public List<LecturerClassOptionViewModel> Classes { get; set; } = new();
    public List<GroupMemberDetailDto> EligibleStudents { get; set; } = new();
    public List<ReusableGroupAssignmentOptionDto> ClassGroupAssignments { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? InfoMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
