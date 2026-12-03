using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;
using ASM_System.Web.Models.Admin;

namespace ASM_System.Web.Services.Interfaces;

public interface IAdminPageService
{
    Task<AdminSettingListViewModel> BuildSettingListViewModelAsync(
        AdminSettingFilterDto filter,
        string? successMessage,
        string? errorMessage,
        CancellationToken cancellationToken = default);

    Task<(AdminSettingFormViewModel? Model, string? ErrorMessage)> BuildEditSettingViewModelAsync(
        long settingId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminSettingDetailDto>> CreateSettingAsync(
        AdminSettingFormViewModel form,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminSettingDetailDto>> UpdateSettingAsync(
        long settingId,
        AdminSettingFormViewModel form,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminSettingDetailDto>> ChangeSettingStatusAsync(
        long settingId,
        bool isActive,
        CancellationToken cancellationToken = default);
}
