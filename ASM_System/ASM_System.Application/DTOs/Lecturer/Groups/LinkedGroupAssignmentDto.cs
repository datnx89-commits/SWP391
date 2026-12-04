namespace ASM_System.Application.DTOs.Lecturer.Groups;

public class LinkedGroupAssignmentDto
{
    public long AssignmentId { get; set; }
    public string TemplateTitle { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int SubmissionVersionNo { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public decimal? FinalScore { get; set; }
    public int TaskCount { get; set; }
}
