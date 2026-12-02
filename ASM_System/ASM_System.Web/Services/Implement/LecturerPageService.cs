using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Application.DTOs.Lecturer.Groups;
using ASM_System.Application.DTOs.Lecturer.Students;
using ASM_System.Web.Models.Lecturer;
using ASM_System.Web.Services.Interfaces;

namespace ASM_System.Web.Services.Implement;

public class LecturerPageService(ILecturerApiClient lecturerApiClient) : ILecturerPageService
{
    private const long MaxImportFileBytes = 10 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExcelExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".xlsx",
        ".xls"
    };

    private static readonly HashSet<string> AllowedEnrollmentStatuses = new(StringComparer.OrdinalIgnoreCase)
    {
        "ENROLLED",
        "COMPLETED",
        "DROPPED"
    };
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
        filter ??= new LecturerClassFilterDto();
        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();
        filter.Status = string.IsNullOrWhiteSpace(filter.Status) ? null : filter.Status.Trim().ToUpperInvariant();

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
        if (classId <= 0)
        {
            return new LecturerClassDetailViewModel
            {
                HasData = false,
                ErrorMessage = "ClassId must be greater than 0."
            };
        }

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

    public async Task<LecturerStudentListViewModel> BuildStudentListViewModelAsync(
        LecturerStudentFilterDto filter,
        StudentImportResultDto? importResult = null,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        filter ??= new LecturerStudentFilterDto();
        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();
        filter.EnrollmentStatus = string.IsNullOrWhiteSpace(filter.EnrollmentStatus)
            ? null
            : filter.EnrollmentStatus.Trim().ToUpperInvariant();

        var studentsTask = lecturerApiClient.GetStudentsAsync(filter, cancellationToken);
        var classesTask = LoadClassOptionsAsync(cancellationToken);
        await Task.WhenAll(studentsTask, classesTask);

        var studentsResponse = studentsTask.Result;
        var pagedData = studentsResponse.Data ?? new PagedResult<LecturerStudentListItemDto>();
        var resolvedError = !string.IsNullOrWhiteSpace(errorMessage)
            ? errorMessage
            : (studentsResponse.Success ? null : studentsResponse.Message);

        return new LecturerStudentListViewModel
        {
            Filter = filter,
            Items = pagedData.Items.Select(MapStudentListRow).ToList(),
            Pagination = pagedData.Pagination,
            Classes = classesTask.Result,
            HasPreviousPage = pagedData.Pagination.Page > 1,
            HasNextPage = pagedData.Pagination.Page < pagedData.Pagination.TotalPages,
            ShowPagination = pagedData.Pagination.TotalPages > 1,
            ImportResult = MapImportSummary(importResult),
            SuccessMessage = successMessage,
            InfoMessage = string.IsNullOrWhiteSpace(resolvedError) && studentsResponse.Success && pagedData.Items.Count == 0
                ? studentsResponse.Message
                : null,
            ErrorMessage = resolvedError
        };
    }

    public async Task<LecturerAddStudentsViewModel> BuildAddStudentsViewModelAsync(
        long? classId,
        string? keyword,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        var trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        var classes = await LoadClassOptionsAsync(cancellationToken);

        var selectedClassId = classId;
        if (!selectedClassId.HasValue && classes.Count > 0)
        {
            selectedClassId = classes[0].ClassId;
        }

        if (!selectedClassId.HasValue || selectedClassId.Value <= 0)
        {
            return new LecturerAddStudentsViewModel
            {
                ClassId = selectedClassId,
                Keyword = trimmedKeyword,
                Classes = classes,
                SuccessMessage = successMessage,
                ErrorMessage = errorMessage ?? (selectedClassId.HasValue ? "ClassId must be greater than 0." : null),
                InfoMessage = !selectedClassId.HasValue ? "No classes are available." : null
            };
        }

        var response = await lecturerApiClient.GetAvailableStudentsAsync(
            selectedClassId.Value,
            trimmedKeyword,
            cancellationToken);

        var data = response.Data ?? new AvailableStudentsResponseDto();
        var resolvedError = !string.IsNullOrWhiteSpace(errorMessage)
            ? errorMessage
            : (response.Success ? null : response.Message);

        return new LecturerAddStudentsViewModel
        {
            ClassId = selectedClassId,
            ClassCode = data.ClassCode,
            Keyword = trimmedKeyword,
            CurrentEnrolledCount = data.CurrentEnrolledCount,
            MaxStudents = data.MaxStudents,
            AvailableSeats = data.AvailableSeats,
            AvailableCount = data.AvailableCount,
            Classes = classes,
            Students = data.Students.Select(s => new AvailableStudentRowViewModel
            {
                StudentId = s.StudentId,
                Username = s.Username,
                FullName = s.FullName,
                Email = s.Email
            }).ToList(),
            SuccessMessage = successMessage,
            InfoMessage = string.IsNullOrWhiteSpace(resolvedError) && response.Success && data.Students.Count == 0
                ? response.Message
                : null,
            ErrorMessage = resolvedError
        };
    }

    public Task<ApiResponse<AddStudentsToClassResultDto>> AddStudentsToClassAsync(
        long classId,
        List<long>? studentIds,
        string? enrollmentStatus,
        CancellationToken cancellationToken = default)
    {
        if (classId <= 0)
        {
            return Task.FromResult(ApiResponse<AddStudentsToClassResultDto>.Fail(
                400,
                "MSG-LECT-STUDENT-02",
                "Class is required."));
        }

        if (studentIds is null || studentIds.Count == 0 || studentIds.Any(id => id <= 0))
        {
            return Task.FromResult(ApiResponse<AddStudentsToClassResultDto>.Fail(
                400,
                "MSG-LECT-STUDENT-03",
                "Select at least one student."));
        }

        var normalizedStatus = string.IsNullOrWhiteSpace(enrollmentStatus)
            ? string.Empty
            : enrollmentStatus.Trim().ToUpperInvariant();
        if (!AllowedEnrollmentStatuses.Contains(normalizedStatus))
        {
            return Task.FromResult(ApiResponse<AddStudentsToClassResultDto>.Fail(
                400,
                "MSG-LECT-STUDENT-04",
                "Enrollment status is not valid."));
        }

        return lecturerApiClient.AddStudentsToClassAsync(
            classId,
            new AddStudentsToClassRequestDto
            {
                StudentIds = studentIds.Distinct().ToList(),
                EnrollmentStatus = normalizedStatus
            },
            cancellationToken);
    }

    public Task<ApiResponse<StudentImportResultDto>> ImportStudentsAsync(
        IFormFile? file,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0)
        {
            return Task.FromResult(ApiResponse<StudentImportResultDto>.Fail(
                400,
                "MSG-LECT-STUDENT-11",
                "No Excel file was selected."));
        }

        if (file.Length > MaxImportFileBytes)
        {
            return Task.FromResult(ApiResponse<StudentImportResultDto>.Fail(
                400,
                "MSG-LECT-STUDENT-12",
                "Excel file size must not exceed 10 MB."));
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExcelExtensions.Contains(extension))
        {
            return Task.FromResult(ApiResponse<StudentImportResultDto>.Fail(
                400,
                "MSG-LECT-STUDENT-12",
                "Only .xlsx or .xls files are supported."));
        }

        return lecturerApiClient.ImportStudentsAsync(file, cancellationToken);
    }

    public async Task<LecturerStudentDetailViewModel> BuildStudentDetailViewModelAsync(
        long classId,
        long studentId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        if (classId <= 0 || studentId <= 0)
        {
            return new LecturerStudentDetailViewModel
            {
                HasData = false,
                ErrorMessage = "Student and class are required."
            };
        }

        var detailTask = lecturerApiClient.GetStudentDetailAsync(classId, studentId, cancellationToken);
        var classesTask = LoadClassOptionsAsync(cancellationToken);
        await Task.WhenAll(detailTask, classesTask);

        var response = detailTask.Result;
        if (!response.Success || response.Data is null)
        {
            return new LecturerStudentDetailViewModel
            {
                HasData = false,
                ErrorMessage = errorMessage ?? response.Message
            };
        }

        var d = response.Data;
        return new LecturerStudentDetailViewModel
        {
            HasData = true,
            ClassId = d.ClassId,
            ClassCode = d.ClassCode,
            SubjectName = d.SubjectName,
            SemesterName = d.SemesterName,
            StudentId = d.StudentId,
            Username = d.Username,
            FullName = d.FullName,
            Email = d.Email,
            PhoneText = string.IsNullOrWhiteSpace(d.Phone) ? "-" : d.Phone,
            GenderText = string.IsNullOrWhiteSpace(d.Gender) ? "-" : d.Gender,
            DateOfBirthText = d.DateOfBirth.HasValue ? d.DateOfBirth.Value.ToString("yyyy-MM-dd") : "-",
            AddressText = string.IsNullOrWhiteSpace(d.Address) ? "-" : d.Address,
            BioText = string.IsNullOrWhiteSpace(d.Bio) ? "-" : d.Bio,
            AccountStatus = d.AccountStatus,
            EnrollmentStatus = d.EnrollmentStatus,
            StatusBadgeClass = GetEnrollmentStatusBadge(d.EnrollmentStatus),
            EnrolledAtText = d.EnrolledAt.ToString("yyyy-MM-dd HH:mm:ss"),
            TargetClassId = d.ClassId,
            Classes = classesTask.Result,
            SuccessMessage = successMessage,
            ErrorMessage = errorMessage
        };
    }

    public Task<ApiResponse<LecturerStudentDetailDto>> UpdateStudentEnrollmentAsync(
        long classId,
        long studentId,
        long targetClassId,
        string? enrollmentStatus,
        CancellationToken cancellationToken = default)
    {
        if (classId <= 0 || studentId <= 0 || targetClassId <= 0)
        {
            return Task.FromResult(ApiResponse<LecturerStudentDetailDto>.Fail(
                400,
                "MSG-LECT-STUDENT-01",
                "Student and class are required."));
        }

        var normalizedStatus = string.IsNullOrWhiteSpace(enrollmentStatus)
            ? string.Empty
            : enrollmentStatus.Trim().ToUpperInvariant();
        if (!AllowedEnrollmentStatuses.Contains(normalizedStatus))
        {
            return Task.FromResult(ApiResponse<LecturerStudentDetailDto>.Fail(
                400,
                "MSG-LECT-STUDENT-04",
                "Enrollment status is not valid."));
        }

        return lecturerApiClient.UpdateStudentEnrollmentAsync(
            classId,
            studentId,
            new UpdateStudentEnrollmentRequestDto
            {
                TargetClassId = targetClassId,
                EnrollmentStatus = normalizedStatus
            },
            cancellationToken);
    }

    private async Task<List<LecturerClassOptionViewModel>> LoadClassOptionsAsync(CancellationToken cancellationToken)
    {
        var response = await lecturerApiClient.GetClassesAsync(
            new LecturerClassFilterDto { Page = 1, PageSize = 50 },
            cancellationToken);

        return (response.Data?.Items ?? new List<LecturerClassListItemDto>())
            .Select(c => new LecturerClassOptionViewModel
            {
                ClassId = c.ClassId,
                ClassCode = c.ClassCode,
                SubjectName = c.SubjectName
            })
            .ToList();
    }

    private static StudentListRowViewModel MapStudentListRow(LecturerStudentListItemDto dto)
    {
        return new StudentListRowViewModel
        {
            ClassId = dto.ClassId,
            ClassCode = dto.ClassCode,
            SubjectName = dto.SubjectName,
            StudentId = dto.StudentId,
            Username = dto.Username,
            FullName = dto.FullName,
            Email = dto.Email,
            EnrollmentStatus = dto.EnrollmentStatus,
            StatusBadgeClass = GetEnrollmentStatusBadge(dto.EnrollmentStatus),
            EnrolledAtText = dto.EnrolledAt.ToString("yyyy-MM-dd HH:mm:ss")
        };
    }

    private static StudentImportSummaryViewModel? MapImportSummary(StudentImportResultDto? dto)
    {
        if (dto is null)
        {
            return null;
        }

        return new StudentImportSummaryViewModel
        {
            TotalRows = dto.TotalRows,
            CreatedCount = dto.CreatedCount,
            SkippedCount = dto.SkippedCount,
            RowErrors = dto.RowErrors.Select(e => new StudentImportRowErrorViewModel
            {
                RowNumber = e.RowNumber,
                Message = e.Message
            }).ToList()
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

    public async Task<LecturerAssignmentListViewModel> BuildAssignmentListViewModelAsync(
        LecturerAssignmentFilterDto filter,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        filter ??= new LecturerAssignmentFilterDto();
        filter.Status = string.IsNullOrWhiteSpace(filter.Status) ? null : filter.Status.Trim().ToUpperInvariant();
        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();

        var assignmentsTask = lecturerApiClient.GetAssignmentsAsync(filter, cancellationToken);
        var classesTask = LoadClassOptionsAsync(cancellationToken);
        await Task.WhenAll(assignmentsTask, classesTask);

        var response = assignmentsTask.Result;
        var paged = response.Data ?? new PagedResult<LecturerAssignmentListItemDto>();
        var resolvedError = !string.IsNullOrWhiteSpace(errorMessage)
            ? errorMessage
            : (response.Success ? null : response.Message);

        return new LecturerAssignmentListViewModel
        {
            Filter = filter,
            Items = paged.Items.Select(MapAssignmentListRow).ToList(),
            Pagination = paged.Pagination,
            Classes = classesTask.Result,
            HasPreviousPage = paged.Pagination.Page > 1,
            HasNextPage = paged.Pagination.Page < paged.Pagination.TotalPages,
            ShowPagination = paged.Pagination.TotalPages > 1,
            SuccessMessage = successMessage,
            InfoMessage = string.IsNullOrWhiteSpace(resolvedError) && response.Success && paged.Items.Count == 0
                ? response.Message
                : null,
            ErrorMessage = resolvedError
        };
    }

    public async Task<LecturerAddAssignmentViewModel> BuildAddAssignmentViewModelAsync(
        long? classId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        var classes = await LoadClassOptionsAsync(cancellationToken);
        var selectedClassId = classId;
        if (!selectedClassId.HasValue && classes.Count > 0)
        {
            selectedClassId = classes[0].ClassId;
        }

        var now = DateTime.Now;
        var defaultOpen = now.ToString("yyyy-MM-ddTHH:mm");
        var defaultDue = now.AddDays(7).ToString("yyyy-MM-ddTHH:mm");

        if (!selectedClassId.HasValue || selectedClassId.Value <= 0)
        {
            return new LecturerAddAssignmentViewModel
            {
                ClassId = selectedClassId,
                OpenAtInput = defaultOpen,
                DueAtInput = defaultDue,
                Classes = classes,
                SuccessMessage = successMessage,
                ErrorMessage = errorMessage ?? (selectedClassId.HasValue ? "ClassId must be greater than 0." : null)
            };
        }

        var optionsResponse = await lecturerApiClient.GetAssignmentSetupOptionsAsync(selectedClassId.Value, cancellationToken);
        var options = optionsResponse.Data ?? new AssignmentSetupOptionsDto();

        return new LecturerAddAssignmentViewModel
        {
            ClassId = selectedClassId,
            ClassCode = options.ClassCode,
            SubjectName = options.SubjectName,
            TemplateId = options.Templates.FirstOrDefault()?.TemplateId,
            OpenAtInput = defaultOpen,
            DueAtInput = defaultDue,
            Classes = classes,
            Templates = options.Templates,
            ReusableAssignments = options.ReusableAssignments,
            EnrolledStudents = options.EnrolledStudents,
            SuccessMessage = successMessage,
            ErrorMessage = errorMessage ?? (optionsResponse.Success ? null : optionsResponse.Message)
        };
    }

    public Task<ApiResponse<LecturerAssignmentDetailDto>> CreateAssignmentAsync(
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return lecturerApiClient.CreateAssignmentAsync(request, cancellationToken);
    }

    public async Task<LecturerAssignmentDetailViewModel> BuildAssignmentDetailViewModelAsync(
        long assignmentId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        if (assignmentId <= 0)
        {
            return new LecturerAssignmentDetailViewModel
            {
                HasData = false,
                ErrorMessage = "Assignment id is required."
            };
        }

        var response = await lecturerApiClient.GetAssignmentDetailAsync(assignmentId, cancellationToken);
        if (!response.Success || response.Data is null)
        {
            return new LecturerAssignmentDetailViewModel
            {
                HasData = false,
                ErrorMessage = errorMessage ?? response.Message
            };
        }

        var d = response.Data;
        return new LecturerAssignmentDetailViewModel
        {
            HasData = true,
            AssignmentId = d.AssignmentId,
            ClassId = d.ClassId,
            ClassCode = d.ClassCode,
            OpenAtInput = d.OpenAt.ToString("yyyy-MM-ddTHH:mm"),
            DueAtInput = d.DueAt.ToString("yyyy-MM-ddTHH:mm"),
            OpenAtText = d.OpenAt.ToString("yyyy-MM-dd HH:mm"),
            DueAtText = d.DueAt.ToString("yyyy-MM-dd HH:mm"),
            Status = d.Status,
            StatusBadgeClass = GetAssignmentStatusBadge(d.Status),
            IsGroupMemberEditable = d.IsGroupMemberEditable,
            Template = d.Template,
            Groups = d.Groups,
            UnassignedStudents = d.UnassignedStudents,
            SuccessMessage = successMessage,
            ErrorMessage = errorMessage
        };
    }

    public Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateAssignmentAsync(
        long assignmentId,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return lecturerApiClient.UpdateAssignmentAsync(assignmentId, request, cancellationToken);
    }

    public Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateDraftAssignmentGroupMembersAsync(
        long assignmentId,
        UpdateDraftAssignmentGroupMembersRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return lecturerApiClient.UpdateDraftAssignmentGroupMembersAsync(assignmentId, request, cancellationToken);
    }

    public async Task<LecturerGroupListViewModel> BuildGroupListViewModelAsync(
        LecturerGroupFilterDto filter,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        filter ??= new LecturerGroupFilterDto();
        filter.Keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();

        var groupsTask = lecturerApiClient.GetGroupsAsync(filter, cancellationToken);
        var classesTask = LoadClassOptionsAsync(cancellationToken);
        await Task.WhenAll(groupsTask, classesTask);

        var response = groupsTask.Result;
        var paged = response.Data ?? new PagedResult<LecturerGroupListItemDto>();
        var resolvedError = !string.IsNullOrWhiteSpace(errorMessage)
            ? errorMessage
            : (response.Success ? null : response.Message);

        return new LecturerGroupListViewModel
        {
            Filter = filter,
            Items = paged.Items.Select(MapGroupListRow).ToList(),
            Pagination = paged.Pagination,
            Classes = classesTask.Result,
            HasPreviousPage = paged.Pagination.Page > 1,
            HasNextPage = paged.Pagination.Page < paged.Pagination.TotalPages,
            ShowPagination = paged.Pagination.TotalPages > 1,
            SuccessMessage = successMessage,
            InfoMessage = string.IsNullOrWhiteSpace(resolvedError) && response.Success && paged.Items.Count == 0
                ? "No groups found."
                : null,
            ErrorMessage = resolvedError
        };
    }

    public async Task<LecturerAddGroupViewModel> BuildAddGroupViewModelAsync(
        long? classId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        var classes = await LoadClassOptionsAsync(cancellationToken);
        var selectedClassId = classId;
        if (!selectedClassId.HasValue && classes.Count > 0)
        {
            selectedClassId = classes[0].ClassId;
        }

        if (!selectedClassId.HasValue || selectedClassId.Value <= 0)
        {
            return new LecturerAddGroupViewModel
            {
                ClassId = selectedClassId,
                Classes = classes,
                SuccessMessage = successMessage,
                ErrorMessage = errorMessage ?? (selectedClassId.HasValue ? "ClassId must be greater than 0." : null),
                InfoMessage = !selectedClassId.HasValue ? "No classes are available." : null
            };
        }

        var response = await lecturerApiClient.GetGroupSetupOptionsAsync(selectedClassId.Value, cancellationToken);
        var data = response.Data ?? new LecturerGroupDetailDto();

        return new LecturerAddGroupViewModel
        {
            ClassId = selectedClassId,
            ClassCode = data.ClassCode,
            SubjectName = data.SubjectName,
            Classes = classes,
            EligibleStudents = data.EligibleClassStudents,
            ClassGroupAssignments = data.ClassGroupAssignments,
            SuccessMessage = successMessage,
            InfoMessage = response.Success && data.EligibleClassStudents.Count == 0
                ? "No enrolled students to create a group."
                : null,
            ErrorMessage = errorMessage ?? (response.Success ? null : response.Message)
        };
    }

    public Task<ApiResponse<LecturerGroupDetailDto>> CreateGroupAsync(
        CreateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return lecturerApiClient.CreateGroupAsync(request, cancellationToken);
    }

    public async Task<LecturerGroupDetailViewModel> BuildGroupDetailViewModelAsync(
        long groupId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default)
    {
        if (groupId <= 0)
        {
            return new LecturerGroupDetailViewModel
            {
                HasData = false,
                ErrorMessage = "Group id is required."
            };
        }

        var response = await lecturerApiClient.GetGroupDetailAsync(groupId, cancellationToken);
        if (!response.Success || response.Data is null)
        {
            return new LecturerGroupDetailViewModel
            {
                HasData = false,
                ErrorMessage = errorMessage ?? response.Message
            };
        }

        var d = response.Data;
        return new LecturerGroupDetailViewModel
        {
            HasData = true,
            GroupId = d.GroupId,
            ClassId = d.ClassId,
            ClassCode = d.ClassCode,
            SubjectName = d.SubjectName,
            GroupName = d.GroupName,
            CreatedByTeacherName = d.CreatedByTeacherName,
            CreatedAtText = d.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
            IsMemberEditable = d.IsMemberEditable,
            SelectedStudentIds = d.Members.Select(m => m.StudentId).ToList(),
            Members = d.Members,
            LinkedAssignments = d.LinkedAssignments,
            EligibleClassStudents = d.EligibleClassStudents,
            ClassGroupAssignments = d.ClassGroupAssignments,
            SuccessMessage = successMessage,
            ErrorMessage = errorMessage
        };
    }

    public Task<ApiResponse<LecturerGroupDetailDto>> UpdateGroupAsync(
        long groupId,
        UpdateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return lecturerApiClient.UpdateGroupAsync(groupId, request, cancellationToken);
    }

    private static AssignmentListRowViewModel MapAssignmentListRow(LecturerAssignmentListItemDto dto)
    {
        return new AssignmentListRowViewModel
        {
            AssignmentId = dto.AssignmentId,
            ClassId = dto.ClassId,
            ClassCode = dto.ClassCode,
            SubjectName = dto.SubjectName,
            TemplateTitle = dto.TemplateTitle,
            SubmissionType = dto.SubmissionType,
            WeightText = $"{dto.Weight:0.##}%",
            GroupCount = dto.GroupCount,
            OpenAtText = dto.OpenAt.ToString("yyyy-MM-dd HH:mm"),
            DueAtText = dto.DueAt.ToString("yyyy-MM-dd HH:mm"),
            Status = dto.Status,
            StatusBadgeClass = GetAssignmentStatusBadge(dto.Status)
        };
    }

    private static GroupListRowViewModel MapGroupListRow(LecturerGroupListItemDto dto)
    {
        return new GroupListRowViewModel
        {
            GroupId = dto.GroupId,
            ClassId = dto.ClassId,
            ClassCode = dto.ClassCode,
            SubjectName = dto.SubjectName,
            GroupName = dto.GroupName,
            MemberCount = dto.MemberCount,
            CreatedByName = dto.CreatedByName,
            CreatedAtText = dto.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
            IsMemberEditable = dto.IsMemberEditable,
            LinkedAssignments = dto.LinkedAssignments
        };
    }

    private static string GetAssignmentStatusBadge(string status)
    {
        return status.Trim().ToUpperInvariant() switch
        {
            "OPEN" => "ams-status-active",
            "CLOSED" => "ams-status-completed",
            _ => "ams-status-enrolled"
        };
    }
}
