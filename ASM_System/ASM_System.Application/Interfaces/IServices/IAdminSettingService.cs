using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IAdminSettingService
{
    Task<ApiResponse<PagedResult<AdminSettingListItemDto>>> GetSettingsAsync(
        AdminSettingFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminSettingDetailDto>> GetSettingDetailAsync(
        long settingId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminSettingDetailDto>> CreateSettingAsync(
        CreateSettingRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminSettingDetailDto>> UpdateSettingAsync(
        long settingId,
        UpdateSettingRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminSettingDetailDto>> ChangeSettingStatusAsync(
        long settingId,
        UpdateSettingStatusRequestDto request,
        CancellationToken cancellationToken = default);
}
