using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Students;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;

namespace ASM_System.Infrastructure.Implement.Services;

public class LecturerStudentService(ILecturerStudentRepository studentRepository)
    : ILecturerStudentService
{
    private const string EnrolledStatus = "ENROLLED";
    private const long MaxImportFileBytes = 10 * 1024 * 1024;

    private static readonly HashSet<string> AllowedEnrollmentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "ENROLLED",
        "COMPLETED",
        "DROPPED"
    };

    private static readonly HashSet<string> AllowedExcelExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".xlsx",
        ".xls"
    };

    public async Task<ApiResponse<PagedResult<LecturerStudentListItemDto>>> GetStudentsAsync(
        long lecturerId,
        LecturerStudentFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<PagedResult<LecturerStudentListItemDto>>(400, "MSG-LECT-STUDENT-13", "LecturerId must be greater than 0.");
        }

        if (filter is null)
        {
            return Fail<PagedResult<LecturerStudentListItemDto>>(400, "MSG-LECT-STUDENT-01", "Filter parameters are required.");
        }

        NormalizeFilter(filter);

        var filterError = ValidateStudentFilter(filter);
        if (filterError is not null)
        {
            return Fail<PagedResult<LecturerStudentListItemDto>>(400, "MSG-LECT-STUDENT-04", filterError);
        }

        if (filter.ClassId.HasValue)
        {
            var accessError = await ValidateClassAccessAsync<PagedResult<LecturerStudentListItemDto>>(
                lecturerId,
                filter.ClassId.Value,
                cancellationToken);
            if (accessError is not null)
            {
                return accessError;
            }
        }

        var (items, totalCount) = await studentRepository.GetPagedLecturerStudentsAsync(
            lecturerId,
            filter.ClassId,
            filter.Keyword,
            filter.EnrollmentStatus,
            filter.Page,
            filter.PageSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)filter.PageSize);
        var paged = new PagedResult<LecturerStudentListItemDto>
        {
            Items = items.Select(MapToListItemDto).ToList(),
            Pagination = new PaginationInfo
            {
                Page = filter.Page,
                PageSize = filter.PageSize,
                TotalItems = totalCount,
                TotalPages = totalPages
            }
        };

        return ApiResponse<PagedResult<LecturerStudentListItemDto>>.Ok(
            paged,
            paged.Items.Count == 0 ? "MSG-LECT-STUDENT-23" : "MSG-LECT-STUDENT-00",
            paged.Items.Count == 0 ? "No available students to display." : "Student list retrieved successfully.");
    }

    public async Task<ApiResponse<AvailableStudentsResponseDto>> GetAvailableStudentsAsync(
        long lecturerId,
        long classId,
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<AvailableStudentsResponseDto>(400, "MSG-LECT-STUDENT-13", "LecturerId must be greater than 0.");
        }

        var trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        if (!string.IsNullOrEmpty(trimmedKeyword) && trimmedKeyword.Length > LecturerInputValidator.MaxKeywordLength)
        {
            return Fail<AvailableStudentsResponseDto>(
                400,
                "MSG-LECT-STUDENT-01",
                $"Keyword must not exceed {LecturerInputValidator.MaxKeywordLength} characters.");
        }

        var (classEntity, accessError) = await LoadOwnedClassAsync<AvailableStudentsResponseDto>(
            lecturerId,
            classId,
            cancellationToken);
        if (accessError is not null)
        {
            return accessError;
        }

        var availableStudents = await studentRepository.GetAvailableStudentsForClassAsync(
            classId,
            trimmedKeyword,
            cancellationToken);

        var currentEnrolledCount = classEntity!.ClassEnrollments.Count(ce => ce.EnrollmentStatus == EnrolledStatus);
        var dto = new AvailableStudentsResponseDto
        {
            ClassId = classEntity.ClassId,
            ClassCode = classEntity.ClassCode,
            CurrentEnrolledCount = currentEnrolledCount,
            MaxStudents = classEntity.MaxStudents,
            AvailableSeats = Math.Max(0, classEntity.MaxStudents - currentEnrolledCount),
            AvailableCount = availableStudents.Count,
            Students = availableStudents.Select(s => new AvailableStudentItemDto
            {
                StudentId = s.UserId,
                Username = s.Username,
                FullName = s.FullName,
                Email = s.Email
            }).ToList()
        };

        return ApiResponse<AvailableStudentsResponseDto>.Ok(
            dto,
            dto.Students.Count == 0 ? "MSG-LECT-STUDENT-23" : "MSG-LECT-STUDENT-00",
            dto.Students.Count == 0
                ? "No available students to display."
                : "Available students retrieved successfully.");
    }

    public async Task<ApiResponse<AddStudentsToClassResultDto>> AddStudentsToClassAsync(
        long lecturerId,
        long classId,
        AddStudentsToClassRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<AddStudentsToClassResultDto>(400, "MSG-LECT-STUDENT-13", "LecturerId must be greater than 0.");
        }

        if (classId <= 0)
        {
            return Fail<AddStudentsToClassResultDto>(400, "MSG-LECT-STUDENT-02", "Class is required.");
        }

        if (request is null || request.StudentIds is null || request.StudentIds.Count == 0)
        {
            return Fail<AddStudentsToClassResultDto>(400, "MSG-LECT-STUDENT-03", "Select at least one student.");
        }

        if (request.StudentIds.Any(id => id <= 0))
        {
            return Fail<AddStudentsToClassResultDto>(400, "MSG-LECT-STUDENT-03", "StudentIds must contain valid positive IDs.");
        }

        var normalizedStatus = NormalizeAndValidateStatus(request.EnrollmentStatus);
        if (normalizedStatus is null)
        {
            return Fail<AddStudentsToClassResultDto>(400, "MSG-LECT-STUDENT-04", "Enrollment status is not valid.");
        }

        var (classEntity, accessError) = await LoadOwnedClassAsync<AddStudentsToClassResultDto>(
            lecturerId,
            classId,
            cancellationToken);
        if (accessError is not null)
        {
            return accessError;
        }

        var distinctIds = request.StudentIds.Distinct().ToList();
        var eligibleStudents = await studentRepository.GetActiveStudentsByIdsAsync(distinctIds, cancellationToken);
        var eligibleIds = eligibleStudents.Select(s => s.UserId).ToHashSet();
        var alreadyInClassIds = await studentRepository.GetEnrolledStudentIdsInClassAsync(classId, cancellationToken);

        var currentEnrolledCount = classEntity!.ClassEnrollments.Count(ce => ce.EnrollmentStatus == EnrolledStatus);
        var remainingSeats = Math.Max(0, classEntity.MaxStudents - currentEnrolledCount);

        var toAdd = new List<ClassEnrollment>();
        var skippedCount = request.StudentIds.Count - distinctIds.Count;
        var now = DateTime.UtcNow;

        foreach (var studentId in distinctIds)
        {
            if (!eligibleIds.Contains(studentId) || alreadyInClassIds.Contains(studentId))
            {
                skippedCount++;
                continue;
            }

            if (normalizedStatus == EnrolledStatus && remainingSeats <= 0)
            {
                skippedCount++;
                continue;
            }

            toAdd.Add(new ClassEnrollment
            {
                ClassId = classId,
                StudentId = studentId,
                EnrollmentStatus = normalizedStatus,
                EnrolledAt = now
            });

            alreadyInClassIds.Add(studentId);
            if (normalizedStatus == EnrolledStatus)
            {
                remainingSeats--;
            }
        }

        if (toAdd.Count == 0)
        {
            return Fail<AddStudentsToClassResultDto>(
                400,
                "MSG-LECT-STUDENT-06",
                "No students were added. Check duplicate enrollment, class capacity, and student status.");
        }

        await studentRepository.AddClassEnrollmentsAsync(toAdd, cancellationToken);
        await studentRepository.SaveChangesAsync(cancellationToken);

        var result = new AddStudentsToClassResultDto
        {
            ClassId = classEntity.ClassId,
            ClassCode = classEntity.ClassCode,
            AddedCount = toAdd.Count,
            SkippedCount = skippedCount,
            AddedStudentIds = toAdd.Select(e => e.StudentId).ToList()
        };

        var message = $"Added {result.AddedCount} student(s) to class successfully.";
        if (result.SkippedCount > 0)
        {
            message += $" Skipped {result.SkippedCount} duplicate or ineligible record(s).";
        }

        return ApiResponse<AddStudentsToClassResultDto>.Ok(result, "MSG-LECT-STUDENT-07", message, 201);
    }

    public async Task<ApiResponse<StudentImportResultDto>> ImportStudentsAsync(
        long lecturerId,
        string fileName,
        Stream fileStream,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<StudentImportResultDto>(403, "MSG-LECT-STUDENT-13", "Lecturer is required.");
        }

        var fileError = ValidateExcelFile(fileName, fileStream);
        if (fileError is not null)
        {
            return fileError;
        }

        List<ParsedStudentImportRow> rows;
        try
        {
            rows = LecturerStudentExcelReader.ReadFirstSheet(fileStream);
        }
        catch (InvalidOperationException ex)
        {
            return Fail<StudentImportResultDto>(400, "MSG-LECT-STUDENT-12", ex.Message);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Fail<StudentImportResultDto>(
                400,
                "MSG-LECT-STUDENT-12",
                "Unable to import students. Check that the file is a valid Excel workbook.");
        }

        if (rows.Count == 0)
        {
            return Fail<StudentImportResultDto>(
                400,
                "MSG-LECT-STUDENT-14",
                "No student rows were found in the first sheet.");
        }

        var result = await ProcessImportRowsAsync(lecturerId, rows, cancellationToken);
        var message = $"Imported {result.CreatedCount} student(s) from {result.TotalRows} row(s). Skipped {result.SkippedCount} row(s).";

        return ApiResponse<StudentImportResultDto>.Ok(result, "MSG-LECT-STUDENT-22", message);
    }

    public async Task<ApiResponse<LecturerStudentDetailDto>> GetStudentDetailAsync(
        long lecturerId,
        long classId,
        long studentId,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerStudentDetailDto>(400, "MSG-LECT-STUDENT-13", "LecturerId must be greater than 0.");
        }

        if (classId <= 0 || studentId <= 0)
        {
            return Fail<LecturerStudentDetailDto>(400, "MSG-LECT-STUDENT-01", "Student and class are required.");
        }

        var accessError = await ValidateClassAccessAsync<LecturerStudentDetailDto>(
            lecturerId,
            classId,
            cancellationToken);
        if (accessError is not null)
        {
            return accessError;
        }

        var enrollment = await studentRepository.GetClassEnrollmentDetailAsync(classId, studentId, cancellationToken);
        if (enrollment is null)
        {
            return Fail<LecturerStudentDetailDto>(404, "MSG-LECT-STUDENT-05", "Enrollment record was not found.");
        }

        return ApiResponse<LecturerStudentDetailDto>.Ok(
            MapToDetailDto(enrollment),
            "MSG-LECT-STUDENT-00",
            "Student enrollment detail retrieved successfully.");
    }

    public async Task<ApiResponse<LecturerStudentDetailDto>> UpdateStudentEnrollmentAsync(
        long lecturerId,
        long classId,
        long studentId,
        UpdateStudentEnrollmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return Fail<LecturerStudentDetailDto>(400, "MSG-LECT-STUDENT-13", "LecturerId must be greater than 0.");
        }

        if (request is null || classId <= 0 || studentId <= 0 || request.TargetClassId <= 0)
        {
            return Fail<LecturerStudentDetailDto>(400, "MSG-LECT-STUDENT-01", "Student and class are required.");
        }

        var normalizedStatus = NormalizeAndValidateStatus(request.EnrollmentStatus);
        if (normalizedStatus is null)
        {
            return Fail<LecturerStudentDetailDto>(400, "MSG-LECT-STUDENT-04", "Enrollment status is not valid.");
        }

        var accessError = await ValidateClassAccessAsync<LecturerStudentDetailDto>(
            lecturerId,
            classId,
            cancellationToken);
        if (accessError is not null)
        {
            return accessError;
        }

        var currentEnrollment = await studentRepository.GetClassEnrollmentDetailAsync(classId, studentId, cancellationToken);
        if (currentEnrollment is null)
        {
            return Fail<LecturerStudentDetailDto>(404, "MSG-LECT-STUDENT-05", "Enrollment record was not found.");
        }

        var targetClass = await studentRepository.GetClassWithEnrollmentsAsync(request.TargetClassId, cancellationToken);
        if (targetClass is null || targetClass.TeacherId != lecturerId)
        {
            return UpdateConflictResponse();
        }

        var isClassChanged = request.TargetClassId != classId;
        if (isClassChanged && await studentRepository.IsStudentEnrolledInClassAsync(request.TargetClassId, studentId, cancellationToken))
        {
            return UpdateConflictResponse();
        }

        var needsSeat = normalizedStatus == EnrolledStatus
                        && (isClassChanged || currentEnrollment.EnrollmentStatus != EnrolledStatus);
        if (needsSeat)
        {
            var enrolledCount = await studentRepository.CountEnrolledStudentsInClassAsync(request.TargetClassId, cancellationToken);
            if (enrolledCount >= targetClass.MaxStudents)
            {
                return UpdateConflictResponse();
            }
        }

        await studentRepository.UpdateEnrollmentAsync(
            currentEnrollment,
            request.TargetClassId,
            normalizedStatus,
            cancellationToken);

        var updated = await studentRepository.GetClassEnrollmentDetailAsync(
            request.TargetClassId,
            studentId,
            cancellationToken);

        return ApiResponse<LecturerStudentDetailDto>.Ok(
            MapToDetailDto(updated!),
            "MSG-LECT-STUDENT-09",
            "Student enrollment updated successfully.");
    }

    private async Task<StudentImportResultDto> ProcessImportRowsAsync(
        long lecturerId,
        List<ParsedStudentImportRow> rows,
        CancellationToken cancellationToken)
    {
        var lecturerClasses = await studentRepository.GetClassesByLecturerAsync(lecturerId, cancellationToken);
        var classByCode = lecturerClasses.ToDictionary(c => c.ClassCode.Trim(), StringComparer.OrdinalIgnoreCase);

        var existingByClass = await studentRepository.GetEnrolledStudentIdsByClassIdsAsync(
            lecturerClasses.Select(c => c.ClassId),
            cancellationToken);
        var remainingSeatsByClass = lecturerClasses.ToDictionary(
            c => c.ClassId,
            c => Math.Max(0, c.MaxStudents - c.ClassEnrollments.Count(ce => ce.EnrollmentStatus == EnrolledStatus)));

        var activeStudents = await studentRepository.GetAllActiveStudentsAsync(cancellationToken);
        var studentsById = activeStudents.ToDictionary(s => s.UserId);
        var studentsByUsername = activeStudents.ToDictionary(s => s.Username.Trim(), StringComparer.OrdinalIgnoreCase);
        var studentsByEmail = activeStudents.ToDictionary(s => s.Email.Trim(), StringComparer.OrdinalIgnoreCase);
        var studentsByFullName = activeStudents
            .GroupBy(s => s.FullName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        var seenPairsInFile = new HashSet<(long ClassId, long StudentId)>();
        var toInsert = new List<ClassEnrollment>();
        var rowErrors = new List<StudentImportRowErrorDto>();
        var now = DateTime.UtcNow;

        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.ClassCode))
            {
                rowErrors.Add(CreateRowError(row.RowNumber, $"Row {row.RowNumber}: class is required."));
                continue;
            }

            if (!classByCode.TryGetValue(row.ClassCode.Trim(), out var targetClass))
            {
                rowErrors.Add(CreateRowError(row.RowNumber, $"Row {row.RowNumber}: class was not found."));
                continue;
            }

            if (!HasAnyIdentifier(row))
            {
                rowErrors.Add(CreateRowError(row.RowNumber, $"Row {row.RowNumber}: student identifier is required."));
                continue;
            }

            var normalizedStatus = NormalizeAndValidateStatus(row.EnrollmentStatus);
            if (normalizedStatus is null)
            {
                rowErrors.Add(CreateRowError(
                    row.RowNumber,
                    $"Row {row.RowNumber}: enrollment_status is required and must be ENROLLED, COMPLETED, or DROPPED."));
                continue;
            }

            var student = ResolveActiveStudent(row, studentsById, studentsByUsername, studentsByEmail, studentsByFullName);
            if (student is null)
            {
                rowErrors.Add(CreateRowError(
                    row.RowNumber,
                    $"Row {row.RowNumber}: student was not found or is already enrolled in the selected class."));
                continue;
            }

            if (!seenPairsInFile.Add((targetClass.ClassId, student.UserId)))
            {
                rowErrors.Add(CreateRowError(
                    row.RowNumber,
                    $"Row {row.RowNumber}: student is duplicated for the same class in the import file."));
                continue;
            }

            if (existingByClass.TryGetValue(targetClass.ClassId, out var existingStudentIds)
                && existingStudentIds.Contains(student.UserId))
            {
                rowErrors.Add(CreateRowError(
                    row.RowNumber,
                    $"Row {row.RowNumber}: student was not found or is already enrolled in the selected class."));
                continue;
            }

            if (normalizedStatus == EnrolledStatus && remainingSeatsByClass[targetClass.ClassId] <= 0)
            {
                rowErrors.Add(CreateRowError(
                    row.RowNumber,
                    $"Row {row.RowNumber}: Some resolved students were skipped because of capacity or duplicate enrollment."));
                continue;
            }

            toInsert.Add(new ClassEnrollment
            {
                ClassId = targetClass.ClassId,
                StudentId = student.UserId,
                EnrollmentStatus = normalizedStatus,
                EnrolledAt = now
            });

            if (normalizedStatus == EnrolledStatus)
            {
                remainingSeatsByClass[targetClass.ClassId]--;
            }
        }

        if (toInsert.Count > 0)
        {
            await studentRepository.AddClassEnrollmentsAsync(toInsert, cancellationToken);
            await studentRepository.SaveChangesAsync(cancellationToken);
        }

        return new StudentImportResultDto
        {
            TotalRows = rows.Count,
            CreatedCount = toInsert.Count,
            SkippedCount = rows.Count - toInsert.Count,
            RowErrors = rowErrors
        };
    }

    private static ApiResponse<StudentImportResultDto>? ValidateExcelFile(string fileName, Stream? fileStream)
    {
        if (string.IsNullOrWhiteSpace(fileName) || fileStream is null || !fileStream.CanRead)
        {
            return Fail<StudentImportResultDto>(400, "MSG-LECT-STUDENT-11", "No Excel file was selected.");
        }

        if (fileStream.CanSeek && fileStream.Length == 0)
        {
            return Fail<StudentImportResultDto>(400, "MSG-LECT-STUDENT-11", "No Excel file was selected.");
        }

        if (fileStream.CanSeek && fileStream.Length > MaxImportFileBytes)
        {
            return Fail<StudentImportResultDto>(400, "MSG-LECT-STUDENT-12", "Excel file size must not exceed 10 MB.");
        }

        var extension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExcelExtensions.Contains(extension))
        {
            return Fail<StudentImportResultDto>(400, "MSG-LECT-STUDENT-12", "Only .xlsx or .xls files are supported.");
        }

        return null;
    }

    private async Task<ApiResponse<T>?> ValidateClassAccessAsync<T>(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken)
    {
        var (_, error) = await LoadOwnedClassAsync<T>(lecturerId, classId, cancellationToken);
        return error;
    }

    private async Task<(Class? ClassEntity, ApiResponse<T>? Error)> LoadOwnedClassAsync<T>(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken)
    {
        if (classId <= 0)
        {
            return (null, Fail<T>(400, "MSG-LECT-STUDENT-02", "ClassId must be greater than 0."));
        }

        var classEntity = await studentRepository.GetClassWithEnrollmentsAsync(classId, cancellationToken);
        if (classEntity is null)
        {
            return (null, Fail<T>(404, "MSG-LECT-CLASS-06", "Class was not found."));
        }

        if (classEntity.TeacherId != lecturerId)
        {
            return (null, Fail<T>(403, "MSG-AUTH-02", "Access denied. You do not have permission to access this class."));
        }

        return (classEntity, null);
    }

    private static void NormalizeFilter(LecturerStudentFilterDto filter)
    {
        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword)
            ? null
            : filter.Keyword.Trim();

        filter.EnrollmentStatus = string.IsNullOrWhiteSpace(filter.EnrollmentStatus)
            ? null
            : filter.EnrollmentStatus.Trim().ToUpperInvariant();
    }

    private static string? ValidateStudentFilter(LecturerStudentFilterDto filter)
    {
        var errors = new List<string>();

        if (!string.IsNullOrEmpty(filter.Keyword)
            && filter.Keyword.Length > LecturerInputValidator.MaxKeywordLength)
        {
            errors.Add($"Keyword must not exceed {LecturerInputValidator.MaxKeywordLength} characters.");
        }

        if (!string.IsNullOrEmpty(filter.EnrollmentStatus)
            && !AllowedEnrollmentStatuses.Contains(filter.EnrollmentStatus))
        {
            errors.Add("Enrollment status is not valid.");
        }

        if (filter.Page is < 1 or > LecturerInputValidator.MaxPageNumber)
        {
            errors.Add($"Page must be between 1 and {LecturerInputValidator.MaxPageNumber}.");
        }

        if (filter.PageSize is < 1 or > LecturerInputValidator.MaxPageSize)
        {
            errors.Add($"PageSize must be between 1 and {LecturerInputValidator.MaxPageSize}.");
        }

        return errors.Count == 0 ? null : string.Join(" ", errors);
    }

    private static string? NormalizeAndValidateStatus(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        var normalized = status.Trim().ToUpperInvariant();
        return AllowedEnrollmentStatuses.Contains(normalized) ? normalized : null;
    }

    private static bool HasAnyIdentifier(ParsedStudentImportRow row)
    {
        return !string.IsNullOrWhiteSpace(row.StudentIdText)
               || !string.IsNullOrWhiteSpace(row.Username)
               || !string.IsNullOrWhiteSpace(row.Email)
               || !string.IsNullOrWhiteSpace(row.FullName);
    }

    private static User? ResolveActiveStudent(
        ParsedStudentImportRow row,
        Dictionary<long, User> studentsById,
        Dictionary<string, User> studentsByUsername,
        Dictionary<string, User> studentsByEmail,
        Dictionary<string, User> studentsByFullName)
    {
        if (!string.IsNullOrWhiteSpace(row.StudentIdText))
        {
            return long.TryParse(row.StudentIdText, out var parsedId)
                   && studentsById.TryGetValue(parsedId, out var byId)
                ? byId
                : null;
        }

        if (!string.IsNullOrWhiteSpace(row.Username))
        {
            return studentsByUsername.TryGetValue(row.Username.Trim(), out var byUsername)
                ? byUsername
                : null;
        }

        if (!string.IsNullOrWhiteSpace(row.Email))
        {
            return studentsByEmail.TryGetValue(row.Email.Trim(), out var byEmail)
                ? byEmail
                : null;
        }

        if (!string.IsNullOrWhiteSpace(row.FullName))
        {
            return studentsByFullName.TryGetValue(row.FullName.Trim(), out var byName)
                ? byName
                : null;
        }

        return null;
    }

    private static LecturerStudentListItemDto MapToListItemDto(ClassEnrollment entity)
    {
        return new LecturerStudentListItemDto
        {
            ClassId = entity.ClassId,
            ClassCode = entity.Class?.ClassCode ?? string.Empty,
            SubjectName = entity.Class?.Subject?.SettingValue ?? string.Empty,
            StudentId = entity.StudentId,
            Username = entity.Student?.Username ?? string.Empty,
            FullName = entity.Student?.FullName ?? string.Empty,
            Email = entity.Student?.Email ?? string.Empty,
            EnrollmentStatus = entity.EnrollmentStatus,
            EnrolledAt = entity.EnrolledAt
        };
    }

    private static LecturerStudentDetailDto MapToDetailDto(ClassEnrollment entity)
    {
        return new LecturerStudentDetailDto
        {
            ClassId = entity.ClassId,
            ClassCode = entity.Class?.ClassCode ?? string.Empty,
            SubjectName = entity.Class?.Subject?.SettingValue ?? string.Empty,
            SemesterName = entity.Class?.Semester?.SettingValue ?? string.Empty,
            StudentId = entity.StudentId,
            Username = entity.Student?.Username ?? string.Empty,
            FullName = entity.Student?.FullName ?? string.Empty,
            Email = entity.Student?.Email ?? string.Empty,
            Phone = entity.Student?.Phone,
            Gender = entity.Student?.Gender,
            DateOfBirth = entity.Student?.DateOfBirth,
            Address = entity.Student?.Address,
            Bio = entity.Student?.Bio,
            AccountStatus = entity.Student?.AccountStatus ?? string.Empty,
            EnrollmentStatus = entity.EnrollmentStatus,
            EnrolledAt = entity.EnrolledAt
        };
    }

    private static StudentImportRowErrorDto CreateRowError(int rowNumber, string message)
    {
        return new StudentImportRowErrorDto
        {
            RowNumber = rowNumber,
            Message = message
        };
    }

    private static ApiResponse<LecturerStudentDetailDto> UpdateConflictResponse()
    {
        return Fail<LecturerStudentDetailDto>(
            409,
            "MSG-LECT-STUDENT-10",
            "Unable to update student enrollment. Check duplicate enrollment, class ownership, and capacity.");
    }

    private static ApiResponse<T> Fail<T>(int statusCode, string messageCode, string message)
    {
        return ApiResponse<T>.Fail(statusCode, messageCode, message);
    }
}
