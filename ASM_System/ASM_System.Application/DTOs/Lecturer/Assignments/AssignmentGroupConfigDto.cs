namespace ASM_System.Application.DTOs.Lecturer.Assignments;

public class AssignmentGroupConfigDto
{
    public string Mode { get; set; } = string.Empty;
    public long? ReuseAssignmentId { get; set; }
    public int? NumberOfGroups { get; set; }
    public List<ManualGroupCreateDto> ManualGroups { get; set; } = new();
}
