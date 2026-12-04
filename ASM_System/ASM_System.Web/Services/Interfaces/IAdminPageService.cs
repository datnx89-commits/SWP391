using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Admin.Classes;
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

    // Admin Classes (UC-14..17 + Import Excel)
    Task<AdminClassListViewModel> BuildClassListViewModelAsync(
        AdminClassFilterDto filter,
        ClassImportResultDto? importResult,
        string? successMessage,
        string? errorMessage,
        CancellationToken cancellationToken = default);

    Task<AdminClassFormViewModel> BuildAddClassViewModelAsync(
        AdminClassFormViewModel? existingForm = null,
        CancellationToken cancellationToken = default);

    Task<(AdminClassFormViewModel? Model, string? ErrorMessage)> BuildClassDetailViewModelAsync(
        long classId,
        AdminClassFormViewModel? existingForm = null,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminClassDetailDto>> CreateClassAsync(
        AdminClassFormViewModel form,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminClassDetailDto>> UpdateClassAsync(
        long classId,
        AdminClassFormViewModel form,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<ClassImportResultDto>> ImportClassesAsync(
        IFormFile? excelFile,
        CancellationToken cancellationToken = default);
}
