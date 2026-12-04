namespace ASM_System.Infrastructure.Implement.Services;

internal sealed class ParsedStudentImportRow
{
    public int RowNumber { get; init; }
    public string ClassCode { get; init; } = string.Empty;
    public string StudentIdText { get; init; } = string.Empty;
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string EnrollmentStatus { get; init; } = string.Empty;
}
