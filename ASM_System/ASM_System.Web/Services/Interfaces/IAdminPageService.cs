using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;
using ASM_System.Web.Models.Admin;

namespace ASM_System.Web.Services.Interfaces;

public interface IAdminPageService
{
    // Settings (UC-18..21)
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

    // Assignment Templates (UC-22..25)
    Task<AdminTemplateListViewModel> BuildTemplateListViewModelAsync(
        AdminTemplateFilterDto filter,
        string? successMessage,
        string? errorMessage,
        CancellationToken cancellationToken = default);

    Task<AdminTemplateFormViewModel> BuildCreateTemplateViewModelAsync(
        AdminTemplateFormViewModel? existingForm = null,
        CancellationToken cancellationToken = default);

    Task<(AdminTemplateFormViewModel? Model, string? ErrorMessage)> BuildEditTemplateViewModelAsync(
        long templateId,
        AdminTemplateFormViewModel? existingForm = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> CreateAssignmentTemplateAsync(
        AdminTemplateFormViewModel form,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> UpdateAssignmentTemplateAsync(
        long templateId,
        AdminTemplateFormViewModel form,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<object?>> DeleteAssignmentTemplateAsync(
        long templateId,
        CancellationToken cancellationToken = default);
}
