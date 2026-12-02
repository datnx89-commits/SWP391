using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;

namespace ASM_System.Infrastructure.Implement.Services;

public class LecturerDashboardService(ILecturerClassRepository lecturerClassRepository)
    : ILecturerDashboardService
{
    private const string ActiveClassStatus = "ACTIVE";
    private const string EnrolledStatus = "ENROLLED";

    public async Task<ApiResponse<LecturerDashboardDto>> GetDashboardAsync(
        long lecturerId,
        long? semesterId,
        CancellationToken cancellationToken = default)
    {
        // 1. Validate optional semester filter
        if (!await IsValidSemesterFilterAsync(semesterId, cancellationToken))
        {
            return InvalidSemesterResponse();
        }

        // 2. Load lecturer info, classes, and active semesters
        var lecturerName = await lecturerClassRepository.GetLecturerFullNameAsync(lecturerId, cancellationToken);
        var classes = await lecturerClassRepository.GetLecturerClassesWithEnrollmentsAsync(
            lecturerId,
            semesterId,
            cancellationToken);
        var semesters = await lecturerClassRepository.GetActiveSemestersAsync(cancellationToken);

        // 3. Map to Dashboard DTO
        var dto = BuildDashboardDto(lecturerName, classes, semesters);

        return ApiResponse<LecturerDashboardDto>.Ok(
            dto,
            "MSG-LECT-DASH-01",
            "Dashboard data retrieved successfully.");
    }

    private async Task<bool> IsValidSemesterFilterAsync(
        long? semesterId,
        CancellationToken cancellationToken)
    {
        if (!semesterId.HasValue)
        {
            return true;
        }

        if (semesterId.Value <= 0)
        {
            return false;
        }

        return await lecturerClassRepository.IsValidSemesterAsync(semesterId.Value, cancellationToken);
    }

    private static ApiResponse<LecturerDashboardDto> InvalidSemesterResponse()
    {
        var errors = new List<ApiErrorItem>
        {
            new()
            {
                Field = "semesterId",
                MessageCode = "MSG-LECT-DASH-02",
                Message = "Invalid semester filter."
            }
        };

        return ApiResponse<LecturerDashboardDto>.Fail(
            400,
            "MSG-LECT-DASH-02",
            "Invalid semester filter.",
            errors);
    }

    private static LecturerDashboardDto BuildDashboardDto(
        string? lecturerName,
        List<Class> classes,
        List<Setting> semesters)
    {
        var workloadList = classes.Select(MapToWorkloadDto).ToList();
        var totalStudents = workloadList.Sum(w => w.EnrolledCount);
        var totalCapacity = workloadList.Sum(w => w.MaxStudents);

        return new LecturerDashboardDto
        {
            LecturerName = string.IsNullOrWhiteSpace(lecturerName) ? "Lecturer" : lecturerName,
            Summary = new LecturerDashboardSummaryDto
            {
                AssignedClasses = workloadList.Count,
                ActiveClasses = workloadList.Count(w => w.Status == ActiveClassStatus),
                TotalStudents = totalStudents,
                TotalCapacity = totalCapacity,
                AvailableSeats = Math.Max(0, totalCapacity - totalStudents)
            },
            ClassWorkload = workloadList,
            Semesters = semesters.Select(MapToSemesterOptionDto).ToList()
        };
    }

    private static ClassWorkloadDto MapToWorkloadDto(Class entity)
    {
        var enrolledCount = entity.ClassEnrollments.Count(ce => ce.EnrollmentStatus == EnrolledStatus);

        return new ClassWorkloadDto
        {
            ClassId = entity.ClassId,
            ClassCode = entity.ClassCode,
            SubjectName = entity.Subject?.SettingValue ?? string.Empty,
            SemesterId = entity.SemesterId,
            SemesterName = entity.Semester?.SettingValue ?? string.Empty,
            EnrolledCount = enrolledCount,
            MaxStudents = entity.MaxStudents,
            Status = entity.Status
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
