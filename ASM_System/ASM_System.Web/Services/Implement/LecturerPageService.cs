using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Web.Models.Lecturer;
using ASM_System.Web.Services.Interfaces;

namespace ASM_System.Web.Services.Implement;

public class LecturerPageService(ILecturerApiClient lecturerApiClient) : ILecturerPageService
{
    public async Task<LecturerDashboardViewModel> BuildDashboardViewModelAsync(
        long? semesterId,
        CancellationToken cancellationToken = default)
    {
        var response = await lecturerApiClient.GetDashboardAsync(semesterId, cancellationToken);
        var data = response.Data ?? new LecturerDashboardDto();
        var summary = data.Summary;

        return new LecturerDashboardViewModel
        {
            SelectedSemesterId = semesterId,
            DisplayLecturerName = string.IsNullOrWhiteSpace(data.LecturerName) ? "Lecturer" : data.LecturerName,
            AssignedClasses = summary.AssignedClasses,
            ActiveClasses = summary.ActiveClasses,
            TotalStudents = summary.TotalStudents,
            TotalCapacity = summary.TotalCapacity,
            AvailableSeats = summary.AvailableSeats,
            UsedCapacityPercent = CalculatePercent(summary.TotalStudents, summary.TotalCapacity),
            Classes = data.ClassWorkload.Select(MapWorkloadItem).ToList(),
            Semesters = data.Semesters.Select(MapSemesterOption).ToList(),
            ErrorMessage = response.Success ? null : response.Message
        };
    }

    public async Task<LecturerClassListViewModel> BuildClassListViewModelAsync(
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var classesTask = lecturerApiClient.GetClassesAsync(filter, cancellationToken);
        var semestersTask = lecturerApiClient.GetActiveSemestersAsync(cancellationToken);
        await Task.WhenAll(classesTask, semestersTask);

        var classesResponse = classesTask.Result;
        var semestersResponse = semestersTask.Result;
        var pagedData = classesResponse.Data ?? new PagedResult<LecturerClassListItemDto>();

        return new LecturerClassListViewModel
        {
            Filter = filter,
            Items = pagedData.Items.Select(MapClassListRow).ToList(),
            Pagination = pagedData.Pagination,
            Semesters = (semestersResponse.Data ?? new List<SemesterOptionDto>()).Select(MapSemesterOption).ToList(),
            HasPreviousPage = pagedData.Pagination.Page > 1,
            HasNextPage = pagedData.Pagination.Page < pagedData.Pagination.TotalPages,
            ShowPagination = pagedData.Pagination.TotalPages > 1,
            InfoMessage = classesResponse.Success && pagedData.Items.Count == 0 ? classesResponse.Message : null,
            ErrorMessage = classesResponse.Success ? null : classesResponse.Message
        };
    }

    public async Task<LecturerClassDetailViewModel> BuildClassDetailViewModelAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        var response = await lecturerApiClient.GetClassDetailAsync(classId, cancellationToken);
        if (!response.Success || response.Data is null)
        {
            return new LecturerClassDetailViewModel
            {
                HasData = false,
                ErrorMessage = response.Message
            };
        }

        var info = response.Data.ClassInfo;
        var summary = response.Data.Summary;

        return new LecturerClassDetailViewModel
        {
            HasData = true,
            ClassId = info.ClassId,
            ClassCode = info.ClassCode,
            SubjectName = info.SubjectName,
            SemesterName = info.SemesterName,
            LecturerName = info.LecturerName,
            Status = info.Status,
            StatusBadgeClass = GetClassStatusBadge(info.Status),
            CreatedAtText = info.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            UpdatedAtText = info.UpdatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            StudentCount = summary.StudentCount,
            MaxStudents = summary.MaxStudents,
            AssignmentCount = summary.AssignmentCount,
            GroupCount = summary.GroupCount,
            Students = response.Data.Students.Select(MapStudentRow).ToList()
        };
    }

    private static ClassWorkloadItemViewModel MapWorkloadItem(ClassWorkloadDto dto)
    {
        return new ClassWorkloadItemViewModel
        {
            ClassId = dto.ClassId,
            ClassCode = dto.ClassCode,
            SubjectName = dto.SubjectName,
            SemesterName = dto.SemesterName,
            EnrolledCount = dto.EnrolledCount,
            MaxStudents = dto.MaxStudents,
            ProgressPercent = CalculatePercent(dto.EnrolledCount, dto.MaxStudents),
            Status = dto.Status,
            StatusBadgeClass = GetClassStatusBadge(dto.Status)
        };
    }

    private static ClassListRowViewModel MapClassListRow(LecturerClassListItemDto dto)
    {
        return new ClassListRowViewModel
        {
            ClassId = dto.ClassId,
            ClassCode = dto.ClassCode,
            SubjectName = dto.SubjectName,
            SemesterName = dto.SemesterName,
            StudentCount = dto.StudentCount,
            MaxStudents = dto.MaxStudents,
            ProgressPercent = CalculatePercent(dto.StudentCount, dto.MaxStudents),
            Status = dto.Status,
            StatusBadgeClass = GetClassStatusBadge(dto.Status)
        };
    }

    private static ClassStudentRowViewModel MapStudentRow(ClassEnrolledStudentDto dto)
    {
        return new ClassStudentRowViewModel
        {
            StudentId = dto.StudentId,
            FullName = dto.FullName,
            Email = dto.Email,
            EnrollmentStatus = dto.EnrollmentStatus,
            StatusBadgeClass = GetEnrollmentStatusBadge(dto.EnrollmentStatus),
            EnrolledAtText = dto.EnrolledAt.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }

    private static SemesterOptionViewModel MapSemesterOption(SemesterOptionDto dto)
    {
        return new SemesterOptionViewModel
        {
            SemesterId = dto.SemesterId,
            SemesterName = dto.SemesterName
        };
    }

    private static int CalculatePercent(int current, int max)
    {
        if (max <= 0)
        {
            return 0;
        }

        return Math.Min(100, (int)Math.Round(current * 100.0 / max));
    }

    private static string GetClassStatusBadge(string status)
    {
        return status.Trim().ToUpperInvariant() switch
        {
            "ACTIVE" => "ams-status-active",
            "COMPLETED" => "ams-status-completed",
            _ => "ams-status-cancelled"
        };
    }

    private static string GetEnrollmentStatusBadge(string status)
    {
        return status.Trim().ToUpperInvariant() switch
        {
            "ENROLLED" => "ams-status-enrolled",
            "COMPLETED" => "ams-status-completed",
            _ => "ams-status-dropped"
        };
    }
}
