namespace ASM_System.Application.DTOs.Lecturer.Dashboard;

public class LecturerDashboardDto
{
    public string LecturerName { get; set; } = string.Empty;
    public LecturerDashboardSummaryDto Summary { get; set; } = new();
    public List<ClassWorkloadDto> ClassWorkload { get; set; } = new();
    public List<SemesterOptionDto> Semesters { get; set; } = new();
}
