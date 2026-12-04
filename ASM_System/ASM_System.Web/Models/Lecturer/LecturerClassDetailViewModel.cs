namespace ASM_System.Web.Models.Lecturer;

public class LecturerClassDetailViewModel
{
    public bool HasData { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public string LecturerName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string StatusBadgeClass { get; set; } = string.Empty;
    public string CreatedAtText { get; set; } = string.Empty;
    public string UpdatedAtText { get; set; } = string.Empty;

    public int StudentCount { get; set; }
    public int MaxStudents { get; set; }
    public int AssignmentCount { get; set; }
    public int GroupCount { get; set; }

    public List<ClassStudentRowViewModel> Students { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
