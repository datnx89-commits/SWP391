using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;

namespace ASM_System.Infrastructure.Implement.Services;

public class LecturerClassService(ILecturerClassRepository lecturerClassRepository)
    : ILecturerClassService
{
    private const string EnrolledStatus = "ENROLLED";
    private static readonly HashSet<string> AllowedClassStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "ACTIVE",
        "COMPLETED",
        "CANCELLED"
    };

    public async Task<ApiResponse<PagedResult<LecturerClassListItemDto>>> GetClassesAsync(
        long lecturerId,
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return ApiResponse<PagedResult<LecturerClassListItemDto>>.Fail(
                400,
                "MSG-LECT-CLASS-03",
                "LecturerId must be greater than 0.");
        }

        if (filter is null)
        {
            return ApiResponse<PagedResult<LecturerClassListItemDto>>.Fail(
                400,
                "MSG-LECT-CLASS-03",
                "Filter parameters are required.");
        }

        NormalizeFilter(filter);

        // 1. Validate filter & pagination parameters
        var validationErrors = await ValidateClassFilterAsync(filter, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ApiResponse<PagedResult<LecturerClassListItemDto>>.Fail(
                400,
                "MSG-LECT-CLASS-03",
                string.Join(" ", validationErrors));
        }

        // 2. Query paged classes from repository
        var (entities, totalCount) = await lecturerClassRepository.GetPagedLecturerClassesAsync(
            lecturerId,
            filter.Keyword,
            filter.SemesterId,
            filter.Status,
            filter.Page,
            filter.PageSize,
            cancellationToken);

        // 3. Build paged response
        var result = BuildPagedResult(entities, totalCount, filter.Page, filter.PageSize);
        var isEmpty = result.Items.Count == 0;

        return ApiResponse<PagedResult<LecturerClassListItemDto>>.Ok(
            result,
            isEmpty ? "MSG-LECT-CLASS-02" : "MSG-LECT-CLASS-01",
            isEmpty ? "No classes found for the selected filters." : "Class list retrieved successfully.");
    }

    public async Task<ApiResponse<LecturerClassDetailDto>> GetClassDetailAsync(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken = default)
    {
        if (lecturerId <= 0)
        {
            return ApiResponse<LecturerClassDetailDto>.Fail(
                400,
                "MSG-LECT-CLASS-03",
                "LecturerId must be greater than 0.");
        }

        // 1. Validate and load class by ID
        if (classId <= 0)
        {
            return ApiResponse<LecturerClassDetailDto>.Fail(
                400,
                "MSG-LECT-CLASS-03",
                "ClassId must be greater than 0.");
        }

        var entity = await lecturerClassRepository.GetClassDetailByIdAsync(classId, cancellationToken);
        if (entity is null)
        {
            return ClassNotFoundResponse();
        }

        // 2. Enforce lecturer ownership
        if (entity.TeacherId != lecturerId)
        {
            return ApiResponse<LecturerClassDetailDto>.Fail(
                403,
                "MSG-LECT-CLASS-05",
                "You do not have permission to view this class.");
        }

        // 3. Map to detail DTO
        var dto = MapToClassDetailDto(entity);

        return ApiResponse<LecturerClassDetailDto>.Ok(
            dto,
            "MSG-LECT-CLASS-04",
            "Class detail retrieved successfully.");
    }

    public async Task<ApiResponse<List<SemesterOptionDto>>> GetActiveSemestersAsync(
        CancellationToken cancellationToken = default)
    {
        var semesters = await lecturerClassRepository.GetActiveSemestersAsync(cancellationToken);
        var items = semesters.Select(MapToSemesterOptionDto).ToList();

        return ApiResponse<List<SemesterOptionDto>>.Ok(
            items,
            "MSG-LECT-CLASS-01",
            "Semesters retrieved successfully.");
    }

    private static void NormalizeFilter(LecturerClassFilterDto filter)
    {
        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword)
            ? null
            : filter.Keyword.Trim();

        filter.Status = string.IsNullOrWhiteSpace(filter.Status)
            ? null
            : filter.Status.Trim().ToUpperInvariant();
    }

    private async Task<List<string>> ValidateClassFilterAsync(
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        if (!string.IsNullOrEmpty(filter.Keyword)
            && filter.Keyword.Length > LecturerInputValidator.MaxKeywordLength)
        {
            errors.Add($"Keyword must not exceed {LecturerInputValidator.MaxKeywordLength} characters.");
        }

        if (filter.Page is < 1 or > LecturerInputValidator.MaxPageNumber)
        {
            errors.Add($"Page must be between 1 and {LecturerInputValidator.MaxPageNumber}.");
        }

        if (filter.PageSize is < 1 or > LecturerInputValidator.MaxPageSize)
        {
            errors.Add($"PageSize must be between 1 and {LecturerInputValidator.MaxPageSize}.");
        }

        if (!string.IsNullOrEmpty(filter.Status)
            && !AllowedClassStatuses.Contains(filter.Status))
        {
            errors.Add("Status must be ACTIVE, COMPLETED, or CANCELLED.");
        }

        var semesterError = await LecturerInputValidator.ValidateSemesterAsync(
            lecturerClassRepository,
            filter.SemesterId,
            cancellationToken);
        if (semesterError is not null)
        {
            errors.Add(semesterError);
        }

        return errors;
    }

    private static ApiResponse<LecturerClassDetailDto> ClassNotFoundResponse()
    {
        return ApiResponse<LecturerClassDetailDto>.Fail(
            404,
            "MSG-LECT-CLASS-06",
            "Class was not found.");
    }

    private static PagedResult<LecturerClassListItemDto> BuildPagedResult(
        List<Class> entities,
        int totalCount,
        int page,
        int pageSize)
    {
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        return new PagedResult<LecturerClassListItemDto>
        {
            Items = entities.Select(MapToClassListItemDto).ToList(),
            Pagination = new PaginationInfo
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalCount,
                TotalPages = totalPages
            }
        };
    }

    private static LecturerClassListItemDto MapToClassListItemDto(Class entity)
    {
        return new LecturerClassListItemDto
        {
            ClassId = entity.ClassId,
            ClassCode = entity.ClassCode,
            SubjectId = entity.SubjectId,
            SubjectName = entity.Subject?.SettingValue ?? string.Empty,
            SemesterId = entity.SemesterId,
            SemesterName = entity.Semester?.SettingValue ?? string.Empty,
            StudentCount = entity.ClassEnrollments.Count(ce => ce.EnrollmentStatus == EnrolledStatus),
            MaxStudents = entity.MaxStudents,
            Status = entity.Status
        };
    }

    private static LecturerClassDetailDto MapToClassDetailDto(Class entity)
    {
        return new LecturerClassDetailDto
        {
            ClassInfo = new ClassInfoDto
            {
                ClassId = entity.ClassId,
                ClassCode = entity.ClassCode,
                SubjectName = entity.Subject?.SettingValue ?? string.Empty,
                SemesterName = entity.Semester?.SettingValue ?? string.Empty,
                LecturerName = entity.Teacher?.FullName ?? string.Empty,
                MaxStudents = entity.MaxStudents,
                Status = entity.Status,
                CreatedAt = entity.CreatedAt,
                UpdatedAt = entity.UpdatedAt
            },
            Summary = new ClassSummaryDto
            {
                StudentCount = entity.ClassEnrollments.Count(ce => ce.EnrollmentStatus == EnrolledStatus),
                MaxStudents = entity.MaxStudents,
                AssignmentCount = entity.Assignments.Count,
                GroupCount = entity.Groups.Count
            },
            Students = entity.ClassEnrollments
                .OrderBy(ce => ce.Student?.FullName ?? string.Empty)
                .Select(MapToEnrolledStudentDto)
                .ToList()
        };
    }

    private static ClassEnrolledStudentDto MapToEnrolledStudentDto(ClassEnrollment enrollment)
    {
        return new ClassEnrolledStudentDto
        {
            StudentId = enrollment.StudentId,
            FullName = enrollment.Student?.FullName ?? string.Empty,
            Email = enrollment.Student?.Email ?? string.Empty,
            EnrollmentStatus = enrollment.EnrollmentStatus,
            EnrolledAt = enrollment.EnrolledAt
        };
    }

    private static SemesterOptionDto MapToSemesterOptionDto(Setting setting)
    {
        return new SemesterOptionDto
        {
            SemesterId = setting.SettingId,
            SemesterKey = setting.SettingKey,
            SemesterName = setting.SettingValue
        };
    }
}
