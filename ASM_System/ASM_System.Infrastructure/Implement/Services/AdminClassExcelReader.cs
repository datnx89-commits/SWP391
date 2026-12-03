using System.Globalization;
using System.Text;
using ExcelDataReader;

namespace ASM_System.Infrastructure.Implement.Services;

internal static class AdminClassExcelReader
{
    private static bool _encodingRegistered;

    public static List<ParsedClassImportRow> ReadFirstSheet(Stream stream)
    {
        if (!_encodingRegistered)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            _encodingRegistered = true;
        }

        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        using var reader = ExcelReaderFactory.CreateReader(stream);

        var rows = new List<ParsedClassImportRow>();
        if (!reader.Read())
        {
            return rows;
        }

        var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var col = 0; col < reader.FieldCount; col++)
        {
            var rawHeader = GetCellString(reader, col);
            var key = NormalizeHeader(rawHeader);
            if (!string.IsNullOrEmpty(key) && !headerMap.ContainsKey(key))
            {
                headerMap[key] = col;
            }
        }

        var classCodeCol = FindColumn(headerMap, "class_code", "classcode", "code") ?? 0;
        var subjectCol = FindColumn(headerMap, "subject", "subject_id", "subject_code", "subject_name") ?? 1;
        var semesterCol = FindColumn(headerMap, "semester", "semester_id", "semester_code", "semester_name") ?? 2;
        var lecturerCol = FindColumn(headerMap, "lecturer", "teacher", "teacher_id", "lecturer_email", "lecturer_name") ?? 3;
        var maxStudentsCol = FindColumn(headerMap, "max_students", "maxstudents", "capacity") ?? 4;
        var statusCol = FindColumn(headerMap, "status", "class_status") ?? 5;

        var rowNumber = 1; // Row 1 is the header row.
        while (reader.Read())
        {
            rowNumber++;

            var classCode = GetCellString(reader, classCodeCol);
            var subject = GetCellString(reader, subjectCol);
            var semester = GetCellString(reader, semesterCol);
            var lecturer = GetCellString(reader, lecturerCol);
            var maxStudents = GetCellString(reader, maxStudentsCol);
            var status = GetCellString(reader, statusCol);

            // Skip completely blank trailing rows.
            if (string.IsNullOrWhiteSpace(classCode) &&
                string.IsNullOrWhiteSpace(subject) &&
                string.IsNullOrWhiteSpace(semester) &&
                string.IsNullOrWhiteSpace(lecturer) &&
                string.IsNullOrWhiteSpace(maxStudents) &&
                string.IsNullOrWhiteSpace(status))
            {
                continue;
            }

            rows.Add(new ParsedClassImportRow
            {
                RowNumber = rowNumber,
                ClassCode = classCode,
                SubjectValue = subject,
                SemesterValue = semester,
                LecturerValue = lecturer,
                MaxStudentsValue = maxStudents,
                StatusValue = status
            });
        }

        return rows;
    }

    private static int? FindColumn(Dictionary<string, int> headerMap, params string[] names)
    {
        foreach (var name in names)
        {
            if (headerMap.TryGetValue(name, out var idx))
            {
                return idx;
            }
        }

        return null;
    }

    private static string NormalizeHeader(string header)
    {
        return header.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
    }

    private static string GetCellString(IExcelDataReader reader, int colIndex)
    {
        if (colIndex < 0 || colIndex >= reader.FieldCount || reader.IsDBNull(colIndex))
        {
            return string.Empty;
        }

        var value = reader.GetValue(colIndex);
        return value switch
        {
            null => string.Empty,
            string s => s.Trim(),
            double d when Math.Abs(d % 1) < 1e-9 => Convert.ToInt64(d).ToString(CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture).Trim(),
            _ => value.ToString()?.Trim() ?? string.Empty
        };
    }
}
