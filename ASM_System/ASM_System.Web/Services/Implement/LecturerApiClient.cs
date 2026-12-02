using System.Net.Http.Headers;
using System.Text.Json;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Web.Services.Interfaces;
using Microsoft.AspNetCore.WebUtilities;

namespace ASM_System.Web.Services.Implement;

public class LecturerApiClient(
    HttpClient httpClient,
    IHttpContextAccessor httpContextAccessor) : ILecturerApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public Task<ApiResponse<LecturerDashboardDto>> GetDashboardAsync(
        long? semesterId,
        CancellationToken cancellationToken = default)
    {
        var url = "api/v1/lecturer/dashboard";
        if (semesterId.HasValue)
        {
            url = QueryHelpers.AddQueryString(url, "semesterId", semesterId.Value.ToString());
        }

        return SendGetAsync<LecturerDashboardDto>(url, cancellationToken);
    }

    public Task<ApiResponse<PagedResult<LecturerClassListItemDto>>> GetClassesAsync(
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var queryParams = new Dictionary<string, string?>
        {
            ["page"] = filter.Page.ToString(),
            ["pageSize"] = filter.PageSize.ToString()
        };

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            queryParams["keyword"] = filter.Keyword.Trim();
        }

        if (filter.SemesterId.HasValue)
        {
            queryParams["semesterId"] = filter.SemesterId.Value.ToString();
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            queryParams["status"] = filter.Status.Trim();
        }

        var url = QueryHelpers.AddQueryString("api/v1/lecturer/classes", queryParams);
        return SendGetAsync<PagedResult<LecturerClassListItemDto>>(url, cancellationToken);
    }

    public Task<ApiResponse<LecturerClassDetailDto>> GetClassDetailAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return SendGetAsync<LecturerClassDetailDto>($"api/v1/lecturer/classes/{classId}", cancellationToken);
    }

    public Task<ApiResponse<List<SemesterOptionDto>>> GetActiveSemestersAsync(
        CancellationToken cancellationToken = default)
    {
        return SendGetAsync<List<SemesterOptionDto>>("api/v1/lecturer/classes/semesters", cancellationToken);
    }

    private async Task<ApiResponse<T>> SendGetAsync<T>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
        AttachBearerTokenIfPresent(request);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!string.IsNullOrWhiteSpace(content))
            {
                var parsed = JsonSerializer.Deserialize<ApiResponse<T>>(content, JsonOptions);
                if (parsed is not null)
                {
                    return parsed;
                }
            }

            return ApiResponse<T>.Fail(
                (int)response.StatusCode,
                "MSG-SYS-01",
                $"API returned HTTP {(int)response.StatusCode}.");
        }
        catch (HttpRequestException ex)
        {
            return ApiResponse<T>.Fail(
                503,
                "MSG-SYS-01",
                $"Unable to connect to ASM_System.API ({ex.Message}). Ensure the API server is running.");
        }
    }

    private void AttachBearerTokenIfPresent(HttpRequestMessage request)
    {
        var context = httpContextAccessor.HttpContext;
        var token = context?.Request.Cookies["access_token"]
                    ?? context?.User?.FindFirst("access_token")?.Value;

        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
    }
}
