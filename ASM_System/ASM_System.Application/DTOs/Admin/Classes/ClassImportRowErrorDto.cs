namespace ASM_System.Application.DTOs.Admin.Classes;

public class ClassImportRowErrorDto
{
    public int RowNumber { get; set; }
    public string MessageCode { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
