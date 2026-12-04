namespace ASM_System.Application.DTOs.Lecturer.Dashboard;

public class LecturerDashboardSummaryDto
{
    public int AssignedClasses { get; set; }
    public int ActiveClasses { get; set; }
    public int TotalStudents { get; set; }
    public int TotalCapacity { get; set; }
    public int AvailableSeats { get; set; }
}
