using ASM_System.Application.DTOs.Admin.Classes;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IAdminClassService
{
    Task<ApiResponse<PagedResult<AdminClassListItemDto>>> GetClassesAsync(
        AdminClassFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminClassFormOptionsDto>> GetFormOptionsAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminClassDetailDto>> GetClassDetailAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminClassDetailDto>> CreateClassAsync(
        CreateAdminClassRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminClassDetailDto>> UpdateClassAsync(
        long classId,
        UpdateAdminClassRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<ClassImportResultDto>> ImportClassesFromExcelAsync(
        Stream fileStream,
        string fileName,
        CancellationToken cancellationToken = default);
}
