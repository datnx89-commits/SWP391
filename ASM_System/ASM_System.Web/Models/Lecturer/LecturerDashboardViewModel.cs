namespace ASM_System.Web.Models.Lecturer;

public class LecturerDashboardViewModel
{
    public long? SelectedSemesterId { get; set; }
    public string DisplayLecturerName { get; set; } = "Lecturer";
    public int AssignedClasses { get; set; }
    public int ActiveClasses { get; set; }
    public int TotalStudents { get; set; }
    public int TotalCapacity { get; set; }
    public int AvailableSeats { get; set; }
    public int UsedCapacityPercent { get; set; }
    public List<ClassWorkloadItemViewModel> Classes { get; set; } = new();
    public List<SemesterOptionViewModel> Semesters { get; set; } = new();
    public string? ErrorMessage { get; set; }
}
