using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Groups;
using ASM_System.Application.DTOs.Lecturer.Students;
using ASM_System.Web.Models.Lecturer;

namespace ASM_System.Web.Services.Interfaces;

public interface ILecturerPageService
{
    Task<LecturerDashboardViewModel> BuildDashboardViewModelAsync(
        long? semesterId,
        CancellationToken cancellationToken = default);

    Task<LecturerClassListViewModel> BuildClassListViewModelAsync(
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<LecturerClassDetailViewModel> BuildClassDetailViewModelAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<LecturerStudentListViewModel> BuildStudentListViewModelAsync(
        LecturerStudentFilterDto filter,
        StudentImportResultDto? importResult = null,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<LecturerAddStudentsViewModel> BuildAddStudentsViewModelAsync(
        long? classId,
        string? keyword,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AddStudentsToClassResultDto>> AddStudentsToClassAsync(
        long classId,
        List<long>? studentIds,
        string? enrollmentStatus,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<StudentImportResultDto>> ImportStudentsAsync(
        IFormFile? file,
        CancellationToken cancellationToken = default);

    Task<LecturerStudentDetailViewModel> BuildStudentDetailViewModelAsync(
        long classId,
        long studentId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerStudentDetailDto>> UpdateStudentEnrollmentAsync(
        long classId,
        long studentId,
        long targetClassId,
        string? enrollmentStatus,
        CancellationToken cancellationToken = default);

    Task<LecturerAssignmentListViewModel> BuildAssignmentListViewModelAsync(
        LecturerAssignmentFilterDto filter,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<LecturerAddAssignmentViewModel> BuildAddAssignmentViewModelAsync(
        long? classId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> CreateAssignmentAsync(
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<LecturerAssignmentDetailViewModel> BuildAssignmentDetailViewModelAsync(
        long assignmentId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateAssignmentAsync(
        long assignmentId,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateDraftAssignmentGroupMembersAsync(
        long assignmentId,
        UpdateDraftAssignmentGroupMembersRequestDto request,
        CancellationToken cancellationToken = default);

    Task<LecturerGroupListViewModel> BuildGroupListViewModelAsync(
        LecturerGroupFilterDto filter,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<LecturerAddGroupViewModel> BuildAddGroupViewModelAsync(
        long? classId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> CreateGroupAsync(
        CreateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default);

    Task<LecturerGroupDetailViewModel> BuildGroupDetailViewModelAsync(
        long groupId,
        string? successMessage = null,
        string? errorMessage = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> UpdateGroupAsync(
        long groupId,
        UpdateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default);
}
