using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;

namespace ASM_System.Application.Interfaces.IServices;

public interface ILecturerAssignmentService
{
    Task<ApiResponse<PagedResult<LecturerAssignmentListItemDto>>> GetAssignmentsAsync(
        long lecturerId,
        LecturerAssignmentFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AssignmentSetupOptionsDto>> GetSetupOptionsAsync(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> GetAssignmentDetailAsync(
        long lecturerId,
        long assignmentId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> CreateAssignmentAsync(
        long lecturerId,
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateAssignmentAsync(
        long lecturerId,
        long assignmentId,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateDraftGroupMembersAsync(
        long lecturerId,
        long assignmentId,
        UpdateDraftAssignmentGroupMembersRequestDto request,
        CancellationToken cancellationToken = default);
}
