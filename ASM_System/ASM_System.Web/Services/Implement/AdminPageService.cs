using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;
using ASM_System.Web.Models.Admin;
using ASM_System.Web.Services.Interfaces;

namespace ASM_System.Web.Services.Implement;

public class AdminPageService(IAdminApiClient apiClient) : IAdminPageService
{
    public async Task<AdminSettingListViewModel> BuildSettingListViewModelAsync(
        AdminSettingFilterDto filter,
        string? successMessage,
        string? errorMessage,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AdminSettingFilterDto();
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 50 ? 10 : filter.PageSize;

        var model = new AdminSettingListViewModel
        {
            Type = string.IsNullOrWhiteSpace(filter.Type) ? "ALL" : filter.Type.Trim().ToUpperInvariant(),
            Status = string.IsNullOrWhiteSpace(filter.Status) ? "ALL" : filter.Status.Trim().ToUpperInvariant(),
            Keyword = filter.Keyword?.Trim(),
            Page = page,
            PageSize = pageSize,
            SuccessMessage = successMessage,
            ErrorMessage = errorMessage
        };

        var response = await apiClient.GetSettingsAsync(new AdminSettingFilterDto
        {
            Type = model.Type,
            Status = model.Status,
            Keyword = model.Keyword,
            Page = model.Page,
            PageSize = model.PageSize
        }, cancellationToken);

        if (!response.Success)
        {
            model.ErrorMessage = string.IsNullOrWhiteSpace(model.ErrorMessage)
                ? response.Message
                : model.ErrorMessage;
            return model;
        }

        if (response.Data is not null)
        {
            model.Items = response.Data.Items;
            model.Pagination = response.Data.Pagination;
        }

        if (model.Items.Count == 0 && string.Equals(response.MessageCode, "MSG-SETTING-22", StringComparison.Ordinal))
        {
            model.InfoMessage = response.Message;
        }

        return model;
    }

    public async Task<(AdminSettingFormViewModel? Model, string? ErrorMessage)> BuildEditSettingViewModelAsync(
        long settingId,
        CancellationToken cancellationToken = default)
    {
        var response = await apiClient.GetSettingDetailAsync(settingId, cancellationToken);
        if (!response.Success || response.Data is null)
        {
            return (null, response.Message);
        }

        var d = response.Data;
        var model = new AdminSettingFormViewModel
        {
            SettingId = d.SettingId,
            Type = d.TypeCode,
            SettingKey = d.SettingKey,
            SettingCode = d.SettingCode,
            SettingValue = d.SettingValue,
            Description = d.Description,
            IsActive = d.IsActive
        };

        return (model, null);
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> CreateSettingAsync(
        AdminSettingFormViewModel form,
        CancellationToken cancellationToken = default)
    {
        var request = new CreateSettingRequestDto
        {
            Type = form.Type,
            SettingCode = form.SettingCode,
            SettingValue = form.SettingValue,
            Description = form.Description
        };

        return await apiClient.CreateSettingAsync(request, cancellationToken);
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> UpdateSettingAsync(
        long settingId,
        AdminSettingFormViewModel form,
        CancellationToken cancellationToken = default)
    {
        var request = new UpdateSettingRequestDto
        {
            Type = form.Type,
            SettingValue = form.SettingValue,
            Description = form.Description,
            IsActive = form.IsActive
        };

        return await apiClient.UpdateSettingAsync(settingId, request, cancellationToken);
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> ChangeSettingStatusAsync(
        long settingId,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.ChangeSettingStatusAsync(
            settingId,
            new UpdateSettingStatusRequestDto { IsActive = isActive },
            cancellationToken);
    }

    public async Task<AdminTemplateListViewModel> BuildTemplateListViewModelAsync(
        AdminTemplateFilterDto filter,
        string? successMessage,
        string? errorMessage,
        CancellationToken cancellationToken = default)
    {
        filter ??= new AdminTemplateFilterDto();
        var page = filter.Page < 1 ? 1 : filter.Page;
        var pageSize = filter.PageSize is < 1 or > 50 ? 8 : filter.PageSize;

        var model = new AdminTemplateListViewModel
        {
            SubjectId = filter.SubjectId.HasValue && filter.SubjectId.Value > 0 ? filter.SubjectId : null,
            Keyword = filter.Keyword?.Trim(),
            Page = page,
            PageSize = pageSize,
            SuccessMessage = successMessage,
            ErrorMessage = errorMessage
        };

        var optionsTask = apiClient.GetAssignmentTemplateOptionsAsync(includeInactiveSubjects: true, cancellationToken);
        var listTask = apiClient.GetAssignmentTemplatesAsync(new AdminTemplateFilterDto
        {
            SubjectId = model.SubjectId,
            Keyword = model.Keyword,
            Page = model.Page,
            PageSize = model.PageSize
        }, cancellationToken);

        await Task.WhenAll(optionsTask, listTask);

        var optionsResponse = optionsTask.Result;
        if (optionsResponse.Success && optionsResponse.Data is not null)
        {
            model.Subjects = optionsResponse.Data.Subjects;
        }

        var listResponse = listTask.Result;
        if (!listResponse.Success)
        {
            model.ErrorMessage = string.IsNullOrWhiteSpace(model.ErrorMessage)
                ? listResponse.Message
                : model.ErrorMessage;
            return model;
        }

        if (listResponse.Data is not null)
        {
            model.Items = listResponse.Data.Items;
            model.Pagination = listResponse.Data.Pagination;
        }

        if (model.Items.Count == 0 && string.Equals(listResponse.MessageCode, "MSG-TEMPLATE-08", StringComparison.Ordinal))
        {
            model.InfoMessage = listResponse.Message;
        }

        return model;
    }

    public async Task<AdminTemplateFormViewModel> BuildCreateTemplateViewModelAsync(
        AdminTemplateFormViewModel? existingForm = null,
        CancellationToken cancellationToken = default)
    {
        var model = existingForm ?? new AdminTemplateFormViewModel();
        var optionsResponse = await apiClient.GetAssignmentTemplateOptionsAsync(
            includeInactiveSubjects: false,
            cancellationToken);

        if (optionsResponse.Success && optionsResponse.Data is not null)
        {
            model.Subjects = optionsResponse.Data.Subjects;
            model.SubmissionTypes = optionsResponse.Data.SubmissionTypes;
        }
        else if (string.IsNullOrWhiteSpace(model.ErrorMessage))
        {
            model.ErrorMessage = optionsResponse.Message;
        }

        return model;
    }

    public async Task<(AdminTemplateFormViewModel? Model, string? ErrorMessage)> BuildEditTemplateViewModelAsync(
        long templateId,
        AdminTemplateFormViewModel? existingForm = null,
        CancellationToken cancellationToken = default)
    {
        var optionsTask = apiClient.GetAssignmentTemplateOptionsAsync(includeInactiveSubjects: true, cancellationToken);
        var detailTask = apiClient.GetAssignmentTemplateDetailAsync(templateId, cancellationToken);
        await Task.WhenAll(optionsTask, detailTask);

        var detailResponse = detailTask.Result;
        if (!detailResponse.Success || detailResponse.Data is null)
        {
            return (null, detailResponse.Message);
        }

        var d = detailResponse.Data;
        var model = existingForm ?? new AdminTemplateFormViewModel
        {
            TemplateId = d.TemplateId,
            SubjectId = d.SubjectId,
            Title = d.Title,
            Description = d.Description,
            Weight = d.Weight,
            SubmissionType = d.SubmissionType
        };

        model.TemplateId = d.TemplateId;
        model.CreatedByName = d.CreatedByName;
        model.AssignmentUsageCount = d.AssignmentUsageCount;

        var optionsResponse = optionsTask.Result;
        if (optionsResponse.Success && optionsResponse.Data is not null)
        {
            // Show all active subjects + keep currently assigned subject if it became inactive.
            model.Subjects = optionsResponse.Data.Subjects
                .Where(s => s.IsActive || s.SettingId == d.SubjectId)
                .ToList();
            model.SubmissionTypes = optionsResponse.Data.SubmissionTypes;
        }

        return (model, null);
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> CreateAssignmentTemplateAsync(
        AdminTemplateFormViewModel form,
        CancellationToken cancellationToken = default)
    {
        var request = new CreateAssignmentTemplateRequestDto
        {
            SubjectId = form.SubjectId,
            Title = form.Title,
            Description = form.Description,
            Weight = form.Weight ?? 0,
            SubmissionType = form.SubmissionType
        };

        return await apiClient.CreateAssignmentTemplateAsync(request, cancellationToken);
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> UpdateAssignmentTemplateAsync(
        long templateId,
        AdminTemplateFormViewModel form,
        CancellationToken cancellationToken = default)
    {
        var request = new UpdateAssignmentTemplateRequestDto
        {
            SubjectId = form.SubjectId,
            Title = form.Title,
            Description = form.Description,
            Weight = form.Weight ?? 0,
            SubmissionType = form.SubmissionType
        };

        return await apiClient.UpdateAssignmentTemplateAsync(templateId, request, cancellationToken);
    }

    public async Task<ApiResponse<object?>> DeleteAssignmentTemplateAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        return await apiClient.DeleteAssignmentTemplateAsync(templateId, cancellationToken);
    }
}
