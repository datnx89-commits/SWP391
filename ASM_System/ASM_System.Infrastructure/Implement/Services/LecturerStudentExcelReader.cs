using System.Text;
using ExcelDataReader;

namespace ASM_System.Infrastructure.Implement.Services;

internal static class LecturerStudentExcelReader
{
    static LecturerStudentExcelReader()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static List<ParsedStudentImportRow> ReadFirstSheet(Stream stream)
    {
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using var reader = ExcelReaderFactory.CreateReader(stream);

        if (!reader.Read())
        {
            return new List<ParsedStudentImportRow>();
        }

        var columnMap = ReadHeaderMap(reader);
        ValidateRequiredHeaders(columnMap);

        var rows = new List<ParsedStudentImportRow>();
        var excelRowNumber = 1;

        while (reader.Read())
        {
            excelRowNumber++;

            var parsed = new ParsedStudentImportRow
            {
                RowNumber = excelRowNumber,
                ClassCode = ReadCell(reader, columnMap, "classcode"),
                StudentIdText = ReadCell(reader, columnMap, "studentid"),
                Username = ReadCell(reader, columnMap, "username"),
                Email = ReadCell(reader, columnMap, "email"),
                FullName = ReadCell(reader, columnMap, "fullname"),
                EnrollmentStatus = ReadCell(reader, columnMap, "enrollmentstatus")
            };

            if (IsCompletelyEmpty(parsed))
            {
                continue;
            }

            rows.Add(parsed);
        }

        return rows;
    }

    private static Dictionary<string, int> ReadHeaderMap(IExcelDataReader reader)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var col = 0; col < reader.FieldCount; col++)
        {
            var rawHeader = reader.GetValue(col)?.ToString();
            var normalized = NormalizeHeader(rawHeader);
            if (!string.IsNullOrEmpty(normalized) && !map.ContainsKey(normalized))
            {
                map[normalized] = col;
            }
        }

        return map;
    }

    private static void ValidateRequiredHeaders(Dictionary<string, int> columnMap)
    {
        var hasClassCode = columnMap.ContainsKey("classcode");
        var hasStatus = columnMap.ContainsKey("enrollmentstatus");
        var hasIdentifier = columnMap.ContainsKey("studentid")
                            || columnMap.ContainsKey("username")
                            || columnMap.ContainsKey("email")
                            || columnMap.ContainsKey("fullname");

        if (!hasClassCode || !hasStatus || !hasIdentifier)
        {
            throw new InvalidOperationException(
                "Missing required Excel columns: class_code, enrollment_status, and a student identifier (student_id, username, email, or full_name).");
        }
    }

    private static string NormalizeHeader(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return string.Empty;
        }

        return header
            .Trim()
            .Replace("_", string.Empty)
            .Replace(" ", string.Empty)
            .Replace("-", string.Empty)
            .ToLowerInvariant();
    }

    private static string ReadCell(
        IExcelDataReader reader,
        Dictionary<string, int> columnMap,
        string normalizedHeader)
    {
        if (!columnMap.TryGetValue(normalizedHeader, out var colIndex))
        {
            return string.Empty;
        }

        return reader.GetValue(colIndex)?.ToString()?.Trim() ?? string.Empty;
    }

    private static bool IsCompletelyEmpty(ParsedStudentImportRow row)
    {
        return string.IsNullOrEmpty(row.ClassCode)
               && string.IsNullOrEmpty(row.StudentIdText)
               && string.IsNullOrEmpty(row.Username)
               && string.IsNullOrEmpty(row.Email)
               && string.IsNullOrEmpty(row.FullName)
               && string.IsNullOrEmpty(row.EnrollmentStatus);
    }
}
