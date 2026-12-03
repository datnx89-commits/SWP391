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
}
