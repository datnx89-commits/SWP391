using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Admin.Classes;
using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Web.Services.Interfaces;

public interface IAdminApiClient
{
    // Settings (UC-18..21)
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

    // Assignment Templates (UC-22..25)
    Task<ApiResponse<PagedResult<AdminTemplateListItemDto>>> GetAssignmentTemplatesAsync(
        AdminTemplateFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateFormOptionsDto>> GetAssignmentTemplateOptionsAsync(
        bool includeInactiveSubjects = false,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> GetAssignmentTemplateDetailAsync(
        long templateId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> CreateAssignmentTemplateAsync(
        CreateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> UpdateAssignmentTemplateAsync(
        long templateId,
        UpdateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<object?>> DeleteAssignmentTemplateAsync(
        long templateId,
        CancellationToken cancellationToken = default);

    // Admin Classes (UC-14..17 + Import Excel)
    Task<ApiResponse<PagedResult<AdminClassListItemDto>>> GetClassesAsync(
        AdminClassFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminClassFormOptionsDto>> GetClassOptionsAsync(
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

    Task<ApiResponse<ClassImportResultDto>> ImportClassesAsync(
        Stream fileStream,
        string fileName,
        string? contentType,
        CancellationToken cancellationToken = default);
}
