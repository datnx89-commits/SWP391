namespace ASM_System.Application.DTOs.Lecturer.Classes;

public class LecturerClassDetailDto
{
    public ClassInfoDto ClassInfo { get; set; } = new();
    public ClassSummaryDto Summary { get; set; } = new();
    public List<ClassEnrolledStudentDto> Students { get; set; } = new();
}
