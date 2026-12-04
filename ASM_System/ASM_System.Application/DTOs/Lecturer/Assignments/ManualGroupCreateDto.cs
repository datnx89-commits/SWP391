namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class ManualGroupCreateDto
{
    public string GroupName { get; set; } = string.Empty;
    public List<long> StudentIds { get; set; } = new();
}
