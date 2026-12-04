namespace ASM_System.Application.DTOs.Admin.Classes;

public class AdminClassFormOptionsDto
{
    public List<AdminClassOptionItemDto> Subjects { get; set; } = new();
    public List<AdminClassOptionItemDto> Semesters { get; set; } = new();
    public List<AdminClassOptionItemDto> Lecturers { get; set; } = new();
    public List<string> Statuses { get; set; } = new() { "ACTIVE", "COMPLETED", "CANCELLED" };
}
