using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IAdminAssignmentTemplateService
{
    Task<ApiResponse<PagedResult<AdminTemplateListItemDto>>> GetTemplatesAsync(
        AdminTemplateFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateFormOptionsDto>> GetFormOptionsAsync(
        bool includeInactiveSubjects = false,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> GetTemplateDetailAsync(
        long templateId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> CreateTemplateAsync(
        long adminUserId,
        CreateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AdminTemplateDetailDto>> UpdateTemplateAsync(
        long templateId,
        UpdateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<object?>> DeleteTemplateAsync(
        long templateId,
        CancellationToken cancellationToken = default);
}
