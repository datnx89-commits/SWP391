using System.Globalization;
using ASM_System.Application.DTOs.Admin.Classes;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Services;

public class AdminClassService(IAdminClassRepository classRepository) : IAdminClassService
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;
    private const int MaxClassCodeLength = 30;

    private static readonly string[] ValidStatuses = { "ACTIVE", "COMPLETED", "CANCELLED" };

    public async Task<ApiResponse<PagedResult<AdminClassListItemDto>>> GetClassesAsync(
        AdminClassFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AdminClassFilterDto();

        var page = filter.Page < 1 ? DefaultPage : filter.Page;
        var pageSize = filter.PageSize is < 1 or > MaxPageSize ? DefaultPageSize : filter.PageSize;

        string? normalizedStatus = null;
        if (!string.IsNullOrWhiteSpace(filter.Status) &&
            !string.Equals(filter.Status.Trim(), "ALL", StringComparison.OrdinalIgnoreCase))
        {
            normalizedStatus = filter.Status.Trim().ToUpperInvariant();
            if (!ValidStatuses.Contains(normalizedStatus))
            {
                return ApiResponse<PagedResult<AdminClassListItemDto>>.Fail(
                    400,
                    "MSG-CLASS-16",
                    "Status must be ACTIVE, COMPLETED, or CANCELLED.");
            }
        }

        var keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();
        var subjectId = filter.SubjectId.HasValue && filter.SubjectId.Value > 0 ? filter.SubjectId : null;
        var semesterId = filter.SemesterId.HasValue && filter.SemesterId.Value > 0 ? filter.SemesterId : null;
        var lecturerId = filter.LecturerId.HasValue && filter.LecturerId.Value > 0 ? filter.LecturerId : null;

        var (items, totalCount) = await classRepository.GetPagedAsync(
            keyword,
            subjectId,
            semesterId,
            lecturerId,
            normalizedStatus,
            page,
            pageSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var paged = new PagedResult<AdminClassListItemDto>
        {
            Items = items.Select(x => MapToListItem(x.ClassEntity, x.EnrolledCount)).ToList(),
            Pagination = new PaginationInfo
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalCount,
                TotalPages = totalPages
            }
        };

        return ApiResponse<PagedResult<AdminClassListItemDto>>.Ok(
            paged,
            "MSG-CLASS-00",
            totalCount == 0 ? "No classes found." : "Class list retrieved successfully.");
    }

    public async Task<ApiResponse<AdminClassFormOptionsDto>> GetFormOptionsAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var activeOnly = !includeInactive;
        var subjects = await classRepository.GetSubjectsAsync(activeOnly, cancellationToken);
        var semesters = await classRepository.GetSemestersAsync(activeOnly, cancellationToken);
        var lecturers = await classRepository.GetLecturersAsync(activeOnly, cancellationToken);

        var options = new AdminClassFormOptionsDto
        {
            Subjects = subjects.Select(s => new AdminClassOptionItemDto
            {
                Id = s.SettingId,
                Code = s.SettingKey,
                Name = s.SettingValue,
                IsActive = s.IsActive
            }).ToList(),
            Semesters = semesters.Select(s => new AdminClassOptionItemDto
            {
                Id = s.SettingId,
                Code = s.SettingKey,
                Name = s.SettingValue,
                IsActive = s.IsActive
            }).ToList(),
            Lecturers = lecturers.Select(u => new AdminClassOptionItemDto
            {
                Id = u.UserId,
                Code = u.Username,
                Name = u.FullName,
                Extra = u.Email,
                IsActive = string.Equals(u.AccountStatus, "ACTIVE", StringComparison.OrdinalIgnoreCase)
            }).ToList(),
            Statuses = ValidStatuses.ToList()
        };

        return ApiResponse<AdminClassFormOptionsDto>.Ok(
            options,
            "MSG-CLASS-00",
            "Class form options retrieved successfully.");
    }

    public async Task<ApiResponse<AdminClassDetailDto>> GetClassDetailAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        if (classId <= 0)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(400, "MSG-CLASS-03", "Class id is required.");
        }

        var entity = await classRepository.GetByIdAsync(classId, trackChanges: false, cancellationToken);
        if (entity is null)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(404, "MSG-CLASS-04", "Class was not found.");
        }

        var (enrolledCount, assignmentCount, groupCount) = await classRepository.GetCountsAsync(classId, cancellationToken);
        return ApiResponse<AdminClassDetailDto>.Ok(
            MapToDetail(entity, enrolledCount, assignmentCount, groupCount),
            "MSG-CLASS-00",
            "Class detail retrieved successfully.");
    }

    public async Task<ApiResponse<AdminClassDetailDto>> CreateClassAsync(
        CreateAdminClassRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-01",
                "Unable to create class. Check duplicate class code and referenced subject, semester, lecturer.");
        }

        var errors = ValidateClassInput(
            request.ClassCode,
            request.SubjectId,
            request.SemesterId,
            request.TeacherId,
            request.MaxStudents,
            request.Status,
            out var normalizedCode,
            out var normalizedStatus);

        if (errors.Count > 0)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-01",
                "Unable to create class. Check duplicate class code and referenced subject, semester, lecturer.",
                errors);
        }

        if (await classRepository.ExistsByClassCodeAsync(normalizedCode, null, cancellationToken))
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                409,
                "MSG-CLASS-01",
                "Unable to create class. Check duplicate class code and referenced subject, semester, lecturer.",
                new List<string> { $"Class code '{normalizedCode}' already exists." });
        }

        if (!await classRepository.IsValidSubjectAsync(request.SubjectId, requireActive: true, cancellationToken))
        {
            errors.Add("Selected subject does not exist or is inactive.");
        }

        if (!await classRepository.IsValidSemesterAsync(request.SemesterId, requireActive: true, cancellationToken))
        {
            errors.Add("Selected semester does not exist or is inactive.");
        }

        if (!await classRepository.IsValidLecturerAsync(request.TeacherId, requireActive: true, cancellationToken))
        {
            errors.Add("Selected lecturer does not exist, is inactive, or does not have the Lecturer role.");
        }

        if (errors.Count > 0)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-01",
                "Unable to create class. Check duplicate class code and referenced subject, semester, lecturer.",
                errors);
        }

        var now = DateTime.UtcNow;
        var entity = new Class
        {
            ClassCode = normalizedCode,
            SubjectId = request.SubjectId,
            SemesterId = request.SemesterId,
            TeacherId = request.TeacherId,
            MaxStudents = request.MaxStudents,
            Status = normalizedStatus,
            CreatedAt = now,
            UpdatedAt = now
        };

        try
        {
            var created = await classRepository.AddAsync(entity, cancellationToken);
            var loaded = await classRepository.GetByIdAsync(created.ClassId, trackChanges: false, cancellationToken)
                ?? created;

            return ApiResponse<AdminClassDetailDto>.Ok(
                MapToDetail(loaded, 0, 0, 0),
                "MSG-CLASS-02",
                "Class created successfully.",
                statusCode: 201);
        }
        catch (DbUpdateException)
        {
            if (await classRepository.ExistsByClassCodeAsync(normalizedCode, null, cancellationToken))
            {
                return ApiResponse<AdminClassDetailDto>.Fail(
                    409,
                    "MSG-CLASS-01",
                    "Unable to create class. Check duplicate class code and referenced subject, semester, lecturer.",
                    new List<string> { $"Class code '{normalizedCode}' already exists." });
            }

            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-01",
                "Unable to create class. Check duplicate class code and referenced subject, semester, lecturer.");
        }
    }

    public async Task<ApiResponse<AdminClassDetailDto>> UpdateClassAsync(
        long classId,
        UpdateAdminClassRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (classId <= 0)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(400, "MSG-CLASS-03", "Class id is required.");
        }

        var entity = await classRepository.GetByIdAsync(classId, trackChanges: true, cancellationToken);
        if (entity is null)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(404, "MSG-CLASS-04", "Class was not found.");
        }

        if (request is null)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-04",
                "Unable to update class. Check duplicate class code and referenced subject, semester, lecturer.");
        }

        var errors = ValidateClassInput(
            request.ClassCode,
            request.SubjectId,
            request.SemesterId,
            request.TeacherId,
            request.MaxStudents,
            request.Status,
            out var normalizedCode,
            out var normalizedStatus);

        if (errors.Count > 0)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-04",
                "Unable to update class. Check duplicate class code and referenced subject, semester, lecturer.",
                errors);
        }

        if (await classRepository.ExistsByClassCodeAsync(normalizedCode, excludeClassId: classId, cancellationToken))
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                409,
                "MSG-CLASS-04",
                "Unable to update class. Check duplicate class code and referenced subject, semester, lecturer.",
                new List<string> { $"Class code '{normalizedCode}' already exists." });
        }

        if (!await classRepository.IsValidSubjectAsync(request.SubjectId, requireActive: request.SubjectId != entity.SubjectId, cancellationToken))
        {
            errors.Add("Selected subject does not exist or is inactive.");
        }

        if (!await classRepository.IsValidSemesterAsync(request.SemesterId, requireActive: request.SemesterId != entity.SemesterId, cancellationToken))
        {
            errors.Add("Selected semester does not exist or is inactive.");
        }

        if (!await classRepository.IsValidLecturerAsync(request.TeacherId, requireActive: request.TeacherId != entity.TeacherId, cancellationToken))
        {
            errors.Add("Selected lecturer does not exist, is inactive, or does not have the Lecturer role.");
        }

        if (errors.Count > 0)
        {
            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-04",
                "Unable to update class. Check duplicate class code and referenced subject, semester, lecturer.",
                errors);
        }

        entity.ClassCode = normalizedCode;
        entity.SubjectId = request.SubjectId;
        entity.SemesterId = request.SemesterId;
        entity.TeacherId = request.TeacherId;
        entity.MaxStudents = request.MaxStudents;
        entity.Status = normalizedStatus;
        entity.UpdatedAt = DateTime.UtcNow;

        try
        {
            await classRepository.UpdateAsync(entity, cancellationToken);
            var reloaded = await classRepository.GetByIdAsync(classId, trackChanges: false, cancellationToken)
                ?? entity;
            var (enrolledCount, assignmentCount, groupCount) = await classRepository.GetCountsAsync(classId, cancellationToken);

            return ApiResponse<AdminClassDetailDto>.Ok(
                MapToDetail(reloaded, enrolledCount, assignmentCount, groupCount),
                "MSG-CLASS-05",
                "Class updated successfully.");
        }
        catch (DbUpdateException)
        {
            if (await classRepository.ExistsByClassCodeAsync(normalizedCode, excludeClassId: classId, cancellationToken))
            {
                return ApiResponse<AdminClassDetailDto>.Fail(
                    409,
                    "MSG-CLASS-04",
                    "Unable to update class. Check duplicate class code and referenced subject, semester, lecturer.",
                    new List<string> { $"Class code '{normalizedCode}' already exists." });
            }

            return ApiResponse<AdminClassDetailDto>.Fail(
                400,
                "MSG-CLASS-04",
                "Unable to update class. Check duplicate class code and referenced subject, semester, lecturer.");
        }
    }

    public async Task<ApiResponse<ClassImportResultDto>> ImportClassesFromExcelAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        if (fileStream is null || string.IsNullOrWhiteSpace(fileName))
        {
            return ApiResponse<ClassImportResultDto>.Fail(400, "MSG-CLASS-06", "No Excel file was selected.");
        }

        var ext = Path.GetExtension(fileName).Trim().ToLowerInvariant();
        if (ext is not (".xlsx" or ".xls"))
        {
            return ApiResponse<ClassImportResultDto>.Fail(400, "MSG-CLASS-08", "Only .xlsx or .xls files are supported.");
        }

        List<ParsedClassImportRow> parsedRows;
        try
        {
            parsedRows = AdminClassExcelReader.ReadFirstSheet(fileStream);
        }
        catch
        {
            return ApiResponse<ClassImportResultDto>.Fail(
                400,
                "MSG-CLASS-07",
                "Unable to import classes. Check that the file is a valid Excel workbook.");
        }

        if (parsedRows.Count == 0)
        {
            return ApiResponse<ClassImportResultDto>.Fail(
                400,
                "MSG-CLASS-09",
                "No class rows were found in the first sheet.");
        }

        var activeSubjects = await classRepository.GetSubjectsAsync(activeOnly: true, cancellationToken);
        var activeSemesters = await classRepository.GetSemestersAsync(activeOnly: true, cancellationToken);
        var activeLecturers = await classRepository.GetLecturersAsync(activeOnly: true, cancellationToken);
        var existingCodes = await classRepository.GetExistingClassCodesAsync(cancellationToken);

        var seenInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var rowErrors = new List<ClassImportRowErrorDto>();
        var createdCount = 0;

        foreach (var row in parsedRows)
        {
            var rawCode = row.ClassCode.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(rawCode) || rawCode.Length > MaxClassCodeLength)
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-10",
                    Message = $"Row {row.RowNumber}: class code is required."
                });
                continue;
            }

            if (!seenInFile.Add(rawCode))
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-11",
                    Message = $"Row {row.RowNumber}: class code is duplicated in the import file."
                });
                continue;
            }

            var subject = ResolveSetting(activeSubjects, "SUBJECT_", row.SubjectValue);
            if (subject is null)
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-12",
                    Message = $"Row {row.RowNumber}: subject was not found."
                });
                continue;
            }

            var semester = ResolveSetting(activeSemesters, "SEMESTER_", row.SemesterValue);
            if (semester is null)
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-13",
                    Message = $"Row {row.RowNumber}: semester was not found."
                });
                continue;
            }

            var lecturer = ResolveLecturer(activeLecturers, row.LecturerValue);
            if (lecturer is null)
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-14",
                    Message = $"Row {row.RowNumber}: lecturer was not found."
                });
                continue;
            }

            if (!int.TryParse(row.MaxStudentsValue.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxStudents)
                || maxStudents <= 0)
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-15",
                    Message = $"Row {row.RowNumber}: capacity must be greater than 0."
                });
                continue;
            }

            var status = string.IsNullOrWhiteSpace(row.StatusValue)
                ? "ACTIVE"
                : row.StatusValue.Trim().ToUpperInvariant();

            if (!ValidStatuses.Contains(status))
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-16",
                    Message = $"Row {row.RowNumber}: status must be ACTIVE, COMPLETED, or CANCELLED."
                });
                continue;
            }

            if (existingCodes.Contains(rawCode))
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-17",
                    Message = $"Row {row.RowNumber}: unable to create class. Check duplicate class code."
                });
                continue;
            }

            var now = DateTime.UtcNow;
            var entity = new Class
            {
                ClassCode = rawCode,
                SubjectId = subject.SettingId,
                SemesterId = semester.SettingId,
                TeacherId = lecturer.UserId,
                MaxStudents = maxStudents,
                Status = status,
                CreatedAt = now,
                UpdatedAt = now
            };

            try
            {
                await classRepository.AddAsync(entity, cancellationToken);
                existingCodes.Add(rawCode);
                createdCount++;
            }
            catch (DbUpdateException)
            {
                rowErrors.Add(new ClassImportRowErrorDto
                {
                    RowNumber = row.RowNumber,
                    MessageCode = "MSG-CLASS-17",
                    Message = $"Row {row.RowNumber}: unable to create class. Check duplicate class code."
                });
            }
        }

        var skippedCount = parsedRows.Count - createdCount;
        var result = new ClassImportResultDto
        {
            TotalRows = parsedRows.Count,
            CreatedCount = createdCount,
            SkippedCount = skippedCount,
            RowErrors = rowErrors
        };

        if (createdCount == 0)
        {
            return ApiResponse<ClassImportResultDto>.Ok(
                result,
                "MSG-CLASS-18",
                $"No class rows were imported. Skipped {skippedCount} row(s).");
        }

        return ApiResponse<ClassImportResultDto>.Ok(
            result,
            "MSG-CLASS-19",
            $"Imported {createdCount} class row(s). Skipped {skippedCount} row(s).");
    }

    private static List<string> ValidateClassInput(
        string? classCode,
        long subjectId,
        long semesterId,
        long teacherId,
        int maxStudents,
        string? status,
        out string normalizedCode,
        out string normalizedStatus)
    {
        var errors = new List<string>();

        normalizedCode = classCode?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(normalizedCode))
        {
            errors.Add("Class code is required.");
        }
        else if (normalizedCode.Length > MaxClassCodeLength)
        {
            errors.Add($"Class code must not exceed {MaxClassCodeLength} characters.");
        }

        if (subjectId <= 0)
        {
            errors.Add("Subject is required.");
        }

        if (semesterId <= 0)
        {
            errors.Add("Semester is required.");
        }

        if (teacherId <= 0)
        {
            errors.Add("Lecturer is required.");
        }

        if (maxStudents <= 0)
        {
            errors.Add("Capacity (max students) must be greater than 0.");
        }

        normalizedStatus = status?.Trim().ToUpperInvariant() ?? string.Empty;
        if (!ValidStatuses.Contains(normalizedStatus))
        {
            errors.Add("Status must be ACTIVE, COMPLETED, or CANCELLED.");
        }

        return errors;
    }

    private static Setting? ResolveSetting(List<Setting> settings, string prefix, string rawValue)
    {
        var value = rawValue.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            var byId = settings.FirstOrDefault(s => s.SettingId == id);
            if (byId is not null) return byId;
        }

        var normalizedKey = value.ToUpperInvariant();
        var byKey = settings.FirstOrDefault(s =>
            string.Equals(s.SettingKey, normalizedKey, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s.SettingKey, $"{prefix}{normalizedKey}", StringComparison.OrdinalIgnoreCase));
        if (byKey is not null) return byKey;

        var byValue = settings.FirstOrDefault(s =>
            string.Equals(s.SettingValue, value, StringComparison.OrdinalIgnoreCase));
        if (byValue is not null) return byValue;

        // Match title portion after "CODE - Name" (e.g. "Java Web Application Development").
        var bySuffix = settings.FirstOrDefault(s =>
        {
            var dashIdx = s.SettingValue.IndexOf(" - ", StringComparison.Ordinal);
            return dashIdx >= 0 &&
                   string.Equals(s.SettingValue[(dashIdx + 3)..].Trim(), value, StringComparison.OrdinalIgnoreCase);
        });
        if (bySuffix is not null) return bySuffix;

        // Unique partial match fallback (e.g. "Software Project" -> "SWP391 - Software Development Project" if unambiguous).
        var partialMatches = settings
            .Where(s => s.SettingValue.Contains(value, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return partialMatches.Count == 1 ? partialMatches[0] : null;
    }

    private static User? ResolveLecturer(List<User> lecturers, string rawValue)
    {
        var value = rawValue.Trim();
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id))
        {
            var byId = lecturers.FirstOrDefault(u => u.UserId == id);
            if (byId is not null) return byId;
        }

        var byExact = lecturers.FirstOrDefault(u =>
            string.Equals(u.Email, value, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(u.Username, value, StringComparison.OrdinalIgnoreCase));
        if (byExact is not null) return byExact;

        var byName = lecturers
            .Where(u => string.Equals(u.FullName, value, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return byName.Count == 1 ? byName[0] : null;
    }

    private static AdminClassListItemDto MapToListItem(Class entity, int enrolledCount)
    {
        return new AdminClassListItemDto
        {
            ClassId = entity.ClassId,
            ClassCode = entity.ClassCode,
            SubjectId = entity.SubjectId,
            SubjectName = entity.Subject?.SettingValue ?? string.Empty,
            SemesterId = entity.SemesterId,
            SemesterName = entity.Semester?.SettingValue ?? string.Empty,
            TeacherId = entity.TeacherId,
            LecturerName = entity.Teacher?.FullName ?? string.Empty,
            EnrolledCount = enrolledCount,
            MaxStudents = entity.MaxStudents,
            Status = entity.Status,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    private static AdminClassDetailDto MapToDetail(
        Class entity,
        int enrolledCount,
        int assignmentCount,
        int groupCount)
    {
        return new AdminClassDetailDto
        {
            ClassId = entity.ClassId,
            ClassCode = entity.ClassCode,
            SubjectId = entity.SubjectId,
            SubjectKey = entity.Subject?.SettingKey ?? string.Empty,
            SubjectName = entity.Subject?.SettingValue ?? string.Empty,
            SemesterId = entity.SemesterId,
            SemesterKey = entity.Semester?.SettingKey ?? string.Empty,
            SemesterName = entity.Semester?.SettingValue ?? string.Empty,
            TeacherId = entity.TeacherId,
            LecturerName = entity.Teacher?.FullName ?? string.Empty,
            LecturerEmail = entity.Teacher?.Email ?? string.Empty,
            EnrolledCount = enrolledCount,
            AssignmentCount = assignmentCount,
            GroupCount = groupCount,
            MaxStudents = entity.MaxStudents,
            Status = entity.Status,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
