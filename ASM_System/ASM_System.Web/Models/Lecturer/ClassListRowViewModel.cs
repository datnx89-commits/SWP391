namespace ASM_System.Web.Models.Lecturer;

public class ClassListRowViewModel
{
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public int StudentCount { get; set; }
    public int MaxStudents { get; set; }
    public int ProgressPercent { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StatusBadgeClass { get; set; } = string.Empty;
}
