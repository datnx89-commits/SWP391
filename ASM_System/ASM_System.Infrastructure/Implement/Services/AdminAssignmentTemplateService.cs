using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Services;

public class AdminAssignmentTemplateService(
    IAdminAssignmentTemplateRepository templateRepository) : IAdminAssignmentTemplateService
{
    private const int DefaultPage = 1;
    private const int DefaultPageSize = 8;
    private const int MaxPageSize = 50;
    private const int MaxTitleLength = 200;

    private const string GroupSubmissionType = "GROUP";
    private const string IndividualSubmissionType = "INDIVIDUAL";

    public async Task<ApiResponse<PagedResult<AdminTemplateListItemDto>>> GetTemplatesAsync(
        AdminTemplateFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AdminTemplateFilterDto();

        var page = filter.Page < 1 ? DefaultPage : filter.Page;
        var pageSize = filter.PageSize is < 1 or > MaxPageSize ? DefaultPageSize : filter.PageSize;
        var keyword = string.IsNullOrWhiteSpace(filter.Keyword) ? null : filter.Keyword.Trim();
        var subjectId = filter.SubjectId.HasValue && filter.SubjectId.Value > 0 ? filter.SubjectId : null;

        var (items, totalCount) = await templateRepository.GetPagedAsync(
            subjectId,
            keyword,
            page,
            pageSize,
            cancellationToken);

        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var paged = new PagedResult<AdminTemplateListItemDto>
        {
            Items = items.Select(x => MapToListItem(x.Template, x.UsageCount)).ToList(),
            Pagination = new PaginationInfo
            {
                Page = page,
                PageSize = pageSize,
                TotalItems = totalCount,
                TotalPages = totalPages
            }
        };

        if (totalCount == 0)
        {
            return ApiResponse<PagedResult<AdminTemplateListItemDto>>.Ok(
                paged,
                "MSG-TEMPLATE-08",
                "No assignment templates found.");
        }

        return ApiResponse<PagedResult<AdminTemplateListItemDto>>.Ok(
            paged,
            "MSG-TEMPLATE-00",
            "Assignment template list retrieved successfully.");
    }

    public async Task<ApiResponse<AdminTemplateFormOptionsDto>> GetFormOptionsAsync(
        bool includeInactiveSubjects = false,
        CancellationToken cancellationToken = default)
    {
        var subjects = await templateRepository.GetSubjectOptionsAsync(
            activeOnly: !includeInactiveSubjects,
            cancellationToken);

        var options = new AdminTemplateFormOptionsDto
        {
            Subjects = subjects.Select(s => new AdminSubjectOptionDto
            {
                SettingId = s.SettingId,
                SettingKey = s.SettingKey,
                SettingValue = s.SettingValue,
                IsActive = s.IsActive
            }).ToList(),
            SubmissionTypes = new List<string> { GroupSubmissionType, IndividualSubmissionType }
        };

        return ApiResponse<AdminTemplateFormOptionsDto>.Ok(
            options,
            "MSG-TEMPLATE-00",
            "Assignment template options retrieved successfully.");
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> GetTemplateDetailAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        if (templateId <= 0)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(404, "MSG-TEMPLATE-07", "Assignment template was not found.");
        }

        var entity = await templateRepository.GetByIdAsync(templateId, trackChanges: false, cancellationToken);
        if (entity is null)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(404, "MSG-TEMPLATE-07", "Assignment template was not found.");
        }

        var usageCount = await templateRepository.GetAssignmentUsageCountAsync(templateId, cancellationToken);
        return ApiResponse<AdminTemplateDetailDto>.Ok(
            MapToDetail(entity, usageCount),
            "MSG-TEMPLATE-00",
            "Assignment template detail retrieved successfully.");
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> CreateTemplateAsync(
        long adminUserId,
        CreateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (adminUserId <= 0)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(401, "MSG-AUTH-01", "Unauthorized. Token is missing, invalid, or expired.");
        }

        if (request is null)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(
                400,
                "MSG-TEMPLATE-05",
                "Unable to create template. Duplicate title or invalid input.");
        }

        var validationErrors = ValidateTemplateFields(
            request.SubjectId,
            request.Title,
            request.Weight,
            request.SubmissionType,
            out var normalizedTitle,
            out var normalizedSubmissionType);

        if (validationErrors.Count > 0)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(
                400,
                "MSG-TEMPLATE-05",
                "Unable to create template. Duplicate title or invalid input.",
                validationErrors);
        }

        if (!await templateRepository.IsValidSubjectAsync(request.SubjectId, requireActive: true, cancellationToken))
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(
                400,
                "MSG-TEMPLATE-05",
                "Unable to create template. Duplicate title or invalid input.",
                new List<string> { "Selected subject does not exist or is inactive." });
        }

        if (await templateRepository.ExistsBySubjectAndTitleAsync(request.SubjectId, normalizedTitle, null, cancellationToken))
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(
                409,
                "MSG-TEMPLATE-05",
                "Unable to create template. Duplicate title or invalid input.",
                new List<string> { "A template with this title already exists for the selected subject." });
        }

        var now = DateTime.UtcNow;
        var entity = new AssignmentTemplate
        {
            SubjectId = request.SubjectId,
            CreatedBySubjectManagerId = adminUserId,
            Title = normalizedTitle,
            Description = request.Description?.Trim() ?? string.Empty,
            Weight = Math.Round(request.Weight, 2, MidpointRounding.AwayFromZero),
            SubmissionType = normalizedSubmissionType,
            CreatedAt = now,
            UpdatedAt = now
        };

        try
        {
            var created = await templateRepository.AddAsync(entity, cancellationToken);
            var loaded = await templateRepository.GetByIdAsync(created.TemplateId, trackChanges: false, cancellationToken)
                ?? created;

            return ApiResponse<AdminTemplateDetailDto>.Ok(
                MapToDetail(loaded, usageCount: 0),
                "MSG-TEMPLATE-04",
                "Assignment template created successfully.",
                statusCode: 201);
        }
        catch (DbUpdateException)
        {
            if (await templateRepository.ExistsBySubjectAndTitleAsync(request.SubjectId, normalizedTitle, null, cancellationToken))
            {
                return ApiResponse<AdminTemplateDetailDto>.Fail(
                    409,
                    "MSG-TEMPLATE-05",
                    "Unable to create template. Duplicate title or invalid input.",
                    new List<string> { "A template with this title already exists for the selected subject." });
            }

            return ApiResponse<AdminTemplateDetailDto>.Fail(
                400,
                "MSG-TEMPLATE-05",
                "Unable to create template. Duplicate title or invalid input.");
        }
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> UpdateTemplateAsync(
        long templateId,
        UpdateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        if (templateId <= 0)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(404, "MSG-TEMPLATE-07", "Assignment template was not found.");
        }

        var entity = await templateRepository.GetByIdAsync(templateId, trackChanges: true, cancellationToken);
        if (entity is null)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(404, "MSG-TEMPLATE-07", "Assignment template was not found.");
        }

        if (request is null)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(400, "MSG-TEMPLATE-07", "Unable to update template.");
        }

        var validationErrors = ValidateTemplateFields(
            request.SubjectId,
            request.Title,
            request.Weight,
            request.SubmissionType,
            out var normalizedTitle,
            out var normalizedSubmissionType);

        if (validationErrors.Count > 0)
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(
                400,
                "MSG-TEMPLATE-07",
                "Unable to update template.",
                validationErrors);
        }

        var requireActiveSubject = request.SubjectId != entity.SubjectId;
        if (!await templateRepository.IsValidSubjectAsync(request.SubjectId, requireActiveSubject, cancellationToken))
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(
                400,
                "MSG-TEMPLATE-07",
                "Unable to update template.",
                new List<string> { "Selected subject does not exist or is inactive." });
        }

        if (await templateRepository.ExistsBySubjectAndTitleAsync(request.SubjectId, normalizedTitle, templateId, cancellationToken))
        {
            return ApiResponse<AdminTemplateDetailDto>.Fail(
                409,
                "MSG-TEMPLATE-07",
                "Unable to update template.",
                new List<string> { "A template with this title already exists for the selected subject." });
        }

        entity.SubjectId = request.SubjectId;
        entity.Title = normalizedTitle;
        entity.Description = request.Description?.Trim() ?? string.Empty;
        entity.Weight = Math.Round(request.Weight, 2, MidpointRounding.AwayFromZero);
        entity.SubmissionType = normalizedSubmissionType;
        entity.UpdatedAt = DateTime.UtcNow;

        try
        {
            await templateRepository.UpdateAsync(entity, cancellationToken);
            var reloaded = await templateRepository.GetByIdAsync(templateId, trackChanges: false, cancellationToken)
                ?? entity;
            var usageCount = await templateRepository.GetAssignmentUsageCountAsync(templateId, cancellationToken);

            return ApiResponse<AdminTemplateDetailDto>.Ok(
                MapToDetail(reloaded, usageCount),
                "MSG-TEMPLATE-06",
                "Assignment template updated successfully.");
        }
        catch (DbUpdateException)
        {
            if (await templateRepository.ExistsBySubjectAndTitleAsync(request.SubjectId, normalizedTitle, templateId, cancellationToken))
            {
                return ApiResponse<AdminTemplateDetailDto>.Fail(
                    409,
                    "MSG-TEMPLATE-07",
                    "Unable to update template.",
                    new List<string> { "A template with this title already exists for the selected subject." });
            }

            return ApiResponse<AdminTemplateDetailDto>.Fail(400, "MSG-TEMPLATE-07", "Unable to update template.");
        }
    }

    public async Task<ApiResponse<object?>> DeleteTemplateAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        if (templateId <= 0)
        {
            return ApiResponse<object?>.Fail(404, "MSG-TEMPLATE-02", "Failed to delete template.");
        }

        var entity = await templateRepository.GetByIdAsync(templateId, trackChanges: true, cancellationToken);
        if (entity is null)
        {
            return ApiResponse<object?>.Fail(404, "MSG-TEMPLATE-02", "Failed to delete template.");
        }

        if (await templateRepository.IsUsedByAnyAssignmentAsync(templateId, cancellationToken))
        {
            return ApiResponse<object?>.Fail(
                409,
                "MSG-TEMPLATE-03",
                "Cannot delete this template because it has already been assigned to classes.");
        }

        try
        {
            await templateRepository.DeleteAsync(entity, cancellationToken);
            return ApiResponse<object?>.Ok(null, "MSG-TEMPLATE-01", "Template deleted successfully.");
        }
        catch (DbUpdateException)
        {
            if (await templateRepository.IsUsedByAnyAssignmentAsync(templateId, cancellationToken))
            {
                return ApiResponse<object?>.Fail(
                    409,
                    "MSG-TEMPLATE-03",
                    "Cannot delete this template because it has already been assigned to classes.");
            }

            return ApiResponse<object?>.Fail(400, "MSG-TEMPLATE-02", "Failed to delete template.");
        }
    }

    private static List<string> ValidateTemplateFields(
        long subjectId,
        string? title,
        decimal weight,
        string? submissionType,
        out string normalizedTitle,
        out string normalizedSubmissionType)
    {
        var errors = new List<string>();

        if (subjectId <= 0)
        {
            errors.Add("Subject is required.");
        }

        normalizedTitle = title?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(normalizedTitle))
        {
            errors.Add("Template title is required.");
        }
        else if (normalizedTitle.Length > MaxTitleLength)
        {
            errors.Add($"Template title must not exceed {MaxTitleLength} characters.");
        }

        if (weight <= 0 || weight > 100)
        {
            errors.Add("Weight must be greater than 0 and less than or equal to 100.");
        }

        normalizedSubmissionType = submissionType?.Trim().ToUpperInvariant() ?? string.Empty;
        if (normalizedSubmissionType is not (GroupSubmissionType or IndividualSubmissionType))
        {
            errors.Add("Submission type must be either GROUP or INDIVIDUAL.");
        }

        return errors;
    }

    private static AdminTemplateListItemDto MapToListItem(AssignmentTemplate entity, int usageCount)
    {
        return new AdminTemplateListItemDto
        {
            TemplateId = entity.TemplateId,
            SubjectId = entity.SubjectId,
            SubjectKey = entity.Subject?.SettingKey ?? string.Empty,
            SubjectName = entity.Subject?.SettingValue ?? string.Empty,
            Title = entity.Title,
            Description = entity.Description,
            Weight = entity.Weight,
            SubmissionType = entity.SubmissionType,
            CreatedByUserId = entity.CreatedBySubjectManagerId,
            CreatedByName = entity.CreatedBySubjectManager?.FullName ?? string.Empty,
            AssignmentUsageCount = usageCount,
            CanDelete = usageCount == 0,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }

    private static AdminTemplateDetailDto MapToDetail(AssignmentTemplate entity, int usageCount)
    {
        return new AdminTemplateDetailDto
        {
            TemplateId = entity.TemplateId,
            SubjectId = entity.SubjectId,
            SubjectKey = entity.Subject?.SettingKey ?? string.Empty,
            SubjectName = entity.Subject?.SettingValue ?? string.Empty,
            Title = entity.Title,
            Description = entity.Description,
            Weight = entity.Weight,
            SubmissionType = entity.SubmissionType,
            CreatedByUserId = entity.CreatedBySubjectManagerId,
            CreatedByName = entity.CreatedBySubjectManager?.FullName ?? string.Empty,
            AssignmentUsageCount = usageCount,
            CanDelete = usageCount == 0,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt
        };
    }
}
