namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class LecturerAssignmentListItemDto
{
    public long AssignmentId { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public long TemplateId { get; set; }
    public string TemplateTitle { get; set; } = string.Empty;
    public string SubmissionType { get; set; } = string.Empty;
    public decimal Weight { get; set; }
    public int GroupCount { get; set; }
    public DateTime OpenAt { get; set; }
    public DateTime DueAt { get; set; }
    public string Status { get; set; } = string.Empty;
}
