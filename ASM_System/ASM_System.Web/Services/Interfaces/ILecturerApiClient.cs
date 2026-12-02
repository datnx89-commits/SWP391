using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Application.DTOs.Lecturer.Groups;
using ASM_System.Application.DTOs.Lecturer.Students;

namespace ASM_System.Web.Services.Interfaces;

public interface ILecturerApiClient
{
    Task<ApiResponse<LecturerDashboardDto>> GetDashboardAsync(
        long? semesterId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<PagedResult<LecturerClassListItemDto>>> GetClassesAsync(
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerClassDetailDto>> GetClassDetailAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<List<SemesterOptionDto>>> GetActiveSemestersAsync(
        CancellationToken cancellationToken = default);

    Task<ApiResponse<PagedResult<LecturerStudentListItemDto>>> GetStudentsAsync(
        LecturerStudentFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AvailableStudentsResponseDto>> GetAvailableStudentsAsync(
        long classId,
        string? keyword,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AddStudentsToClassResultDto>> AddStudentsToClassAsync(
        long classId,
        AddStudentsToClassRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<StudentImportResultDto>> ImportStudentsAsync(
        IFormFile file,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerStudentDetailDto>> GetStudentDetailAsync(
        long classId,
        long studentId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerStudentDetailDto>> UpdateStudentEnrollmentAsync(
        long classId,
        long studentId,
        UpdateStudentEnrollmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<PagedResult<LecturerAssignmentListItemDto>>> GetAssignmentsAsync(
        LecturerAssignmentFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AssignmentSetupOptionsDto>> GetAssignmentSetupOptionsAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> GetAssignmentDetailAsync(
        long assignmentId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> CreateAssignmentAsync(
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateAssignmentAsync(
        long assignmentId,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateDraftAssignmentGroupMembersAsync(
        long assignmentId,
        UpdateDraftAssignmentGroupMembersRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<PagedResult<LecturerGroupListItemDto>>> GetGroupsAsync(
        LecturerGroupFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> GetGroupSetupOptionsAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> GetGroupDetailAsync(
        long groupId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> CreateGroupAsync(
        CreateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> UpdateGroupAsync(
        long groupId,
        UpdateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default);
}
