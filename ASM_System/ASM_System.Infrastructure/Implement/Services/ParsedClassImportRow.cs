namespace ASM_System.Infrastructure.Implement.Services;

internal class ParsedClassImportRow
{
    public int RowNumber { get; set; }
    public string ClassCode { get; set; } = string.Empty;
    public string SubjectValue { get; set; } = string.Empty;
    public string SemesterValue { get; set; } = string.Empty;
    public string LecturerValue { get; set; } = string.Empty;
    public string MaxStudentsValue { get; set; } = string.Empty;
    public string StatusValue { get; set; } = string.Empty;
}
