namespace ASM_System.Web.Models.Lecturer;

public class LecturerAddStudentsViewModel
{
    public long? ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string? Keyword { get; set; }
    public string EnrollmentStatus { get; set; } = "ENROLLED";
    public int CurrentEnrolledCount { get; set; }
    public int MaxStudents { get; set; }
    public int AvailableSeats { get; set; }
    public int AvailableCount { get; set; }
    public List<LecturerClassOptionViewModel> Classes { get; set; } = new();
    public List<AvailableStudentRowViewModel> Students { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? InfoMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
