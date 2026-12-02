namespace ASM_System.Web.Models.Lecturer;

public class LecturerStudentDetailViewModel
{
    public bool HasData { get; set; }
    public long ClassId { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectName { get; set; } = string.Empty;
    public string SemesterName { get; set; } = string.Empty;
    public long StudentId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneText { get; set; } = string.Empty;
    public string GenderText { get; set; } = string.Empty;
    public string DateOfBirthText { get; set; } = string.Empty;
    public string AddressText { get; set; } = string.Empty;
    public string BioText { get; set; } = string.Empty;
    public string AccountStatus { get; set; } = string.Empty;
    public string EnrollmentStatus { get; set; } = string.Empty;
    public string StatusBadgeClass { get; set; } = string.Empty;
    public string EnrolledAtText { get; set; } = string.Empty;
    public long TargetClassId { get; set; }
    public List<LecturerClassOptionViewModel> Classes { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }
}
