namespace ASM_System.Web.Models.Lecturer;

public class AssignmentListRowViewModel
{
    public long AssignmentId { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string TemplateTitle { get; set; } = string.Empty;
    public string SubmissionType { get; set; } = string.Empty;
    public string WeightText { get; set; } = string.Empty;
    public int GroupCount { get; set; }
    public string OpenAtText { get; set; } = string.Empty;
    public string DueAtText { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusBadgeClass { get; set; } = string.Empty;
}
