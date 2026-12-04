namespace ASM_System.Web.Models.Lecturer;

public class StudentImportSummaryViewModel
{
    public int TotalRows { get; set; }
    public int CreatedCount { get; set; }
    public int SkippedCount { get; set; }
    public List<StudentImportRowErrorViewModel> RowErrors { get; set; } = new();
}
