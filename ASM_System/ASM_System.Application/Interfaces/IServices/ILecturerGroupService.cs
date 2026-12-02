using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Groups;

namespace ASM_System.Application.Interfaces.IServices;

public interface ILecturerGroupService
{
    Task<ApiResponse<PagedResult<LecturerGroupListItemDto>>> GetGroupsAsync(
        long lecturerId,
        LecturerGroupFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> GetGroupDetailAsync(
        long lecturerId,
        long groupId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> GetCreateGroupSetupAsync(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> CreateGroupAsync(
        long lecturerId,
        CreateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerGroupDetailDto>> UpdateGroupAsync(
        long lecturerId,
        long groupId,
        UpdateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default);
}
