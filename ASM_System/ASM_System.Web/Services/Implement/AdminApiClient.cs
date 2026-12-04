using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Admin.Classes;
using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;
using ASM_System.Web.Services.Interfaces;
using Microsoft.AspNetCore.WebUtilities;

namespace ASM_System.Web.Services.Implement;

public class AdminApiClient(HttpClient httpClient) : IAdminApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<ApiResponse<PagedResult<AdminSettingListItemDto>>> GetSettingsAsync(
        AdminSettingFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["page"] = (filter.Page < 1 ? 1 : filter.Page).ToString(),
            ["pageSize"] = (filter.PageSize < 1 ? 10 : filter.PageSize).ToString()
        };

        if (!string.IsNullOrWhiteSpace(filter.Type))
        {
            query["type"] = filter.Type.Trim();
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query["status"] = filter.Status.Trim();
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            query["keyword"] = filter.Keyword.Trim();
        }

        var url = QueryHelpers.AddQueryString("api/v1/admin/settings", query);
        return await SendAsync<PagedResult<AdminSettingListItemDto>>(
            () => httpClient.GetAsync(url, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> GetSettingDetailAsync(
        long settingId,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminSettingDetailDto>(
            () => httpClient.GetAsync($"api/v1/admin/settings/{settingId}", cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> CreateSettingAsync(
        CreateSettingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminSettingDetailDto>(
            () => httpClient.PostAsJsonAsync("api/v1/admin/settings", request, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> UpdateSettingAsync(
        long settingId,
        UpdateSettingRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminSettingDetailDto>(
            () => httpClient.PutAsJsonAsync($"api/v1/admin/settings/{settingId}", request, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminSettingDetailDto>> ChangeSettingStatusAsync(
        long settingId,
        UpdateSettingStatusRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminSettingDetailDto>(
            () => httpClient.PatchAsJsonAsync($"api/v1/admin/settings/{settingId}/status", request, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<PagedResult<AdminTemplateListItemDto>>> GetAssignmentTemplatesAsync(
        AdminTemplateFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["page"] = (filter.Page < 1 ? 1 : filter.Page).ToString(),
            ["pageSize"] = (filter.PageSize < 1 ? 8 : filter.PageSize).ToString()
        };

        if (filter.SubjectId.HasValue && filter.SubjectId.Value > 0)
        {
            query["subjectId"] = filter.SubjectId.Value.ToString();
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            query["keyword"] = filter.Keyword.Trim();
        }

        var url = QueryHelpers.AddQueryString("api/v1/admin/assignment-templates", query);
        return await SendAsync<PagedResult<AdminTemplateListItemDto>>(
            () => httpClient.GetAsync(url, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminTemplateFormOptionsDto>> GetAssignmentTemplateOptionsAsync(
        bool includeInactiveSubjects = false,
        CancellationToken cancellationToken = default)
    {
        var url = includeInactiveSubjects
            ? "api/v1/admin/assignment-templates/options?includeInactiveSubjects=true"
            : "api/v1/admin/assignment-templates/options";
        return await SendAsync<AdminTemplateFormOptionsDto>(
            () => httpClient.GetAsync(url, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> GetAssignmentTemplateDetailAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminTemplateDetailDto>(
            () => httpClient.GetAsync($"api/v1/admin/assignment-templates/{templateId}", cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> CreateAssignmentTemplateAsync(
        CreateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminTemplateDetailDto>(
            () => httpClient.PostAsJsonAsync("api/v1/admin/assignment-templates", request, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminTemplateDetailDto>> UpdateAssignmentTemplateAsync(
        long templateId,
        UpdateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminTemplateDetailDto>(
            () => httpClient.PutAsJsonAsync($"api/v1/admin/assignment-templates/{templateId}", request, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<object?>> DeleteAssignmentTemplateAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<object?>(
            () => httpClient.DeleteAsync($"api/v1/admin/assignment-templates/{templateId}", cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<PagedResult<AdminClassListItemDto>>> GetClassesAsync(
        AdminClassFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var query = new Dictionary<string, string?>
        {
            ["page"] = (filter.Page < 1 ? 1 : filter.Page).ToString(),
            ["pageSize"] = (filter.PageSize < 1 ? 10 : filter.PageSize).ToString()
        };

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            query["keyword"] = filter.Keyword.Trim();
        }

        if (filter.SubjectId.HasValue && filter.SubjectId.Value > 0)
        {
            query["subjectId"] = filter.SubjectId.Value.ToString();
        }

        if (filter.SemesterId.HasValue && filter.SemesterId.Value > 0)
        {
            query["semesterId"] = filter.SemesterId.Value.ToString();
        }

        if (filter.LecturerId.HasValue && filter.LecturerId.Value > 0)
        {
            query["lecturerId"] = filter.LecturerId.Value.ToString();
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            query["status"] = filter.Status.Trim();
        }

        var url = QueryHelpers.AddQueryString("api/v1/admin/classes", query);
        return await SendAsync<PagedResult<AdminClassListItemDto>>(
            () => httpClient.GetAsync(url, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminClassFormOptionsDto>> GetClassOptionsAsync(
        bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var url = includeInactive
            ? "api/v1/admin/classes/options?includeInactive=true"
            : "api/v1/admin/classes/options";
        return await SendAsync<AdminClassFormOptionsDto>(
            () => httpClient.GetAsync(url, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminClassDetailDto>> GetClassDetailAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminClassDetailDto>(
            () => httpClient.GetAsync($"api/v1/admin/classes/{classId}", cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminClassDetailDto>> CreateClassAsync(
        CreateAdminClassRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminClassDetailDto>(
            () => httpClient.PostAsJsonAsync("api/v1/admin/classes", request, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<AdminClassDetailDto>> UpdateClassAsync(
        long classId,
        UpdateAdminClassRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return await SendAsync<AdminClassDetailDto>(
            () => httpClient.PutAsJsonAsync($"api/v1/admin/classes/{classId}", request, cancellationToken),
            cancellationToken);
    }

    public async Task<ApiResponse<ClassImportResultDto>> ImportClassesAsync(
        Stream fileStream,
        string fileName,
        string? contentType,
        CancellationToken cancellationToken = default)
    {
        using var form = new MultipartFormDataContent();
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(contentType) ? "application/octet-stream" : contentType);
        form.Add(streamContent, "file", fileName);

        return await SendAsync<ClassImportResultDto>(
            () => httpClient.PostAsync("api/v1/admin/classes/import", form, cancellationToken),
            cancellationToken);
    }

    private static async Task<ApiResponse<T>> SendAsync<T>(
        Func<Task<HttpResponseMessage>> sendRequest,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await sendRequest();
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(content))
            {
                var parsed = JsonSerializer.Deserialize<ApiResponse<T>>(content, JsonOptions);
                if (parsed is not null)
                {
                    if (parsed.StatusCode == 0)
                    {
                        parsed.StatusCode = (int)response.StatusCode;
                    }

                    return parsed;
                }
            }

            return ApiResponse<T>.Fail(
                (int)response.StatusCode,
                "MSG-SYS-01",
                response.IsSuccessStatusCode
                    ? "Empty response from API server."
                    : $"API request failed with status {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return ApiResponse<T>.Fail(
                503,
                "MSG-SYS-01",
                "Unable to connect to ASM_System.API. Please ensure the API service is running.");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ApiResponse<T>.Fail(
                504,
                "MSG-SYS-01",
                "Request to ASM_System.API timed out.");
        }
    }
}
