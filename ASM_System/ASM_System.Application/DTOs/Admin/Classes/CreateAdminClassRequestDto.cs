namespace ASM_System.Application.DTOs.Admin.Classes;

public class CreateAdminClassRequestDto
{
    public string ClassCode { get; set; } = string.Empty;
    public long SubjectId { get; set; }
    public long SemesterId { get; set; }
    public long TeacherId { get; set; }
    public int MaxStudents { get; set; }
    public string Status { get; set; } = "ACTIVE";
}
