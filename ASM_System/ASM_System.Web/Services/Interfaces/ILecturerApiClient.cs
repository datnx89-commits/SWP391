using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;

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
}
