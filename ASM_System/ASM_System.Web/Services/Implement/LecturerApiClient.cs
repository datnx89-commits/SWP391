using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Application.DTOs.Lecturer.Groups;
using ASM_System.Application.DTOs.Lecturer.Students;
using ASM_System.Web.Services.Interfaces;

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
        var url = semesterId.HasValue
            ? $"api/v1/lecturer/dashboard?semesterId={semesterId.Value}"
            : "api/v1/lecturer/dashboard";

        return SendGetAsync<LecturerDashboardDto>(url, cancellationToken);
    }

    public Task<ApiResponse<PagedResult<LecturerClassListItemDto>>> GetClassesAsync(
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/v1/lecturer/classes?page={filter.Page}&pageSize={filter.PageSize}";

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            url += $"&keyword={Uri.EscapeDataString(filter.Keyword.Trim())}";
        }

        if (filter.SemesterId.HasValue)
        {
            url += $"&semesterId={filter.SemesterId.Value}";
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            url += $"&status={Uri.EscapeDataString(filter.Status.Trim())}";
        }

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

    public Task<ApiResponse<PagedResult<LecturerStudentListItemDto>>> GetStudentsAsync(
        LecturerStudentFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/v1/lecturer/students?page={filter.Page}&pageSize={filter.PageSize}";

        if (filter.ClassId.HasValue)
        {
            url += $"&classId={filter.ClassId.Value}";
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            url += $"&keyword={Uri.EscapeDataString(filter.Keyword.Trim())}";
        }

        if (!string.IsNullOrWhiteSpace(filter.EnrollmentStatus))
        {
            url += $"&enrollmentStatus={Uri.EscapeDataString(filter.EnrollmentStatus.Trim())}";
        }

        return SendGetAsync<PagedResult<LecturerStudentListItemDto>>(url, cancellationToken);
    }

    public Task<ApiResponse<AvailableStudentsResponseDto>> GetAvailableStudentsAsync(
        long classId,
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        var url = string.IsNullOrWhiteSpace(keyword)
            ? $"api/v1/lecturer/classes/{classId}/available-students"
            : $"api/v1/lecturer/classes/{classId}/available-students?keyword={Uri.EscapeDataString(keyword.Trim())}";

        return SendGetAsync<AvailableStudentsResponseDto>(url, cancellationToken);
    }

    public Task<ApiResponse<AddStudentsToClassResultDto>> AddStudentsToClassAsync(
        long classId,
        AddStudentsToClassRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<AddStudentsToClassResultDto>(
            HttpMethod.Post,
            $"api/v1/lecturer/classes/{classId}/students",
            request,
            cancellationToken);
    }

    public async Task<ApiResponse<StudentImportResultDto>> ImportStudentsAsync(
        IFormFile file,
        CancellationToken cancellationToken = default)
    {
        using var formData = new MultipartFormDataContent();
        await using var stream = file.OpenReadStream();
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(
            string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);

        formData.Add(fileContent, "file", file.FileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/lecturer/students/import")
        {
            Content = formData
        };

        return await SendRequestAsync<StudentImportResultDto>(request, cancellationToken);
    }

    public Task<ApiResponse<LecturerStudentDetailDto>> GetStudentDetailAsync(
        long classId,
        long studentId,
        CancellationToken cancellationToken = default)
    {
        return SendGetAsync<LecturerStudentDetailDto>(
            $"api/v1/lecturer/classes/{classId}/students/{studentId}",
            cancellationToken);
    }

    public Task<ApiResponse<LecturerStudentDetailDto>> UpdateStudentEnrollmentAsync(
        long classId,
        long studentId,
        UpdateStudentEnrollmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<LecturerStudentDetailDto>(
            HttpMethod.Put,
            $"api/v1/lecturer/classes/{classId}/students/{studentId}",
            request,
            cancellationToken);
    }

    public Task<ApiResponse<PagedResult<LecturerAssignmentListItemDto>>> GetAssignmentsAsync(
        LecturerAssignmentFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/v1/lecturer/assignments?page={filter.Page}&pageSize={filter.PageSize}";

        if (filter.ClassId.HasValue)
        {
            url += $"&classId={filter.ClassId.Value}";
        }

        if (!string.IsNullOrWhiteSpace(filter.Status))
        {
            url += $"&status={Uri.EscapeDataString(filter.Status.Trim())}";
        }

        if (filter.DueFrom.HasValue)
        {
            url += $"&dueFrom={Uri.EscapeDataString(filter.DueFrom.Value.ToString("O"))}";
        }

        if (filter.DueTo.HasValue)
        {
            url += $"&dueTo={Uri.EscapeDataString(filter.DueTo.Value.ToString("O"))}";
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            url += $"&keyword={Uri.EscapeDataString(filter.Keyword.Trim())}";
        }

        return SendGetAsync<PagedResult<LecturerAssignmentListItemDto>>(url, cancellationToken);
    }

    public Task<ApiResponse<AssignmentSetupOptionsDto>> GetAssignmentSetupOptionsAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return SendGetAsync<AssignmentSetupOptionsDto>(
            $"api/v1/lecturer/classes/{classId}/assignment-setup-options",
            cancellationToken);
    }

    public Task<ApiResponse<LecturerAssignmentDetailDto>> GetAssignmentDetailAsync(
        long assignmentId,
        CancellationToken cancellationToken = default)
    {
        return SendGetAsync<LecturerAssignmentDetailDto>(
            $"api/v1/lecturer/assignments/{assignmentId}",
            cancellationToken);
    }

    public Task<ApiResponse<LecturerAssignmentDetailDto>> CreateAssignmentAsync(
        CreateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<LecturerAssignmentDetailDto>(
            HttpMethod.Post,
            "api/v1/lecturer/assignments",
            request,
            cancellationToken);
    }

    public Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateAssignmentAsync(
        long assignmentId,
        UpdateAssignmentRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<LecturerAssignmentDetailDto>(
            HttpMethod.Put,
            $"api/v1/lecturer/assignments/{assignmentId}",
            request,
            cancellationToken);
    }

    public Task<ApiResponse<LecturerAssignmentDetailDto>> UpdateDraftAssignmentGroupMembersAsync(
        long assignmentId,
        UpdateDraftAssignmentGroupMembersRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<LecturerAssignmentDetailDto>(
            HttpMethod.Put,
            $"api/v1/lecturer/assignments/{assignmentId}/groups/members",
            request,
            cancellationToken);
    }

    public Task<ApiResponse<PagedResult<LecturerGroupListItemDto>>> GetGroupsAsync(
        LecturerGroupFilterDto filter,
        CancellationToken cancellationToken = default)
    {
        var url = $"api/v1/lecturer/groups?page={filter.Page}&pageSize={filter.PageSize}";

        if (filter.ClassId.HasValue)
        {
            url += $"&classId={filter.ClassId.Value}";
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            url += $"&keyword={Uri.EscapeDataString(filter.Keyword.Trim())}";
        }

        return SendGetAsync<PagedResult<LecturerGroupListItemDto>>(url, cancellationToken);
    }

    public Task<ApiResponse<LecturerGroupDetailDto>> GetGroupSetupOptionsAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return SendGetAsync<LecturerGroupDetailDto>(
            $"api/v1/lecturer/classes/{classId}/group-setup-options",
            cancellationToken);
    }

    public Task<ApiResponse<LecturerGroupDetailDto>> GetGroupDetailAsync(
        long groupId,
        CancellationToken cancellationToken = default)
    {
        return SendGetAsync<LecturerGroupDetailDto>(
            $"api/v1/lecturer/groups/{groupId}",
            cancellationToken);
    }

    public Task<ApiResponse<LecturerGroupDetailDto>> CreateGroupAsync(
        CreateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<LecturerGroupDetailDto>(
            HttpMethod.Post,
            "api/v1/lecturer/groups",
            request,
            cancellationToken);
    }

    public Task<ApiResponse<LecturerGroupDetailDto>> UpdateGroupAsync(
        long groupId,
        UpdateLecturerGroupRequestDto request,
        CancellationToken cancellationToken = default)
    {
        return SendJsonAsync<LecturerGroupDetailDto>(
            HttpMethod.Put,
            $"api/v1/lecturer/groups/{groupId}",
            request,
            cancellationToken);
    }

    private async Task<ApiResponse<T>> SendGetAsync<T>(string relativeUrl, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
        return await SendRequestAsync<T>(request, cancellationToken);
    }

    private async Task<ApiResponse<T>> SendJsonAsync<T>(
        HttpMethod method,
        string relativeUrl,
        object body,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, relativeUrl)
        {
            Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
        };

        return await SendRequestAsync<T>(request, cancellationToken);
    }

    private async Task<ApiResponse<T>> SendRequestAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        AttachBearerTokenIfPresent(request);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return BuildErrorResponse<T>((int)response.StatusCode, content);
            }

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

    private static ApiResponse<T> BuildErrorResponse<T>(int statusCode, string content)
    {
        var trimmed = content.Trim();
        if (trimmed.StartsWith('{'))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<ApiResponse<T>>(trimmed, JsonOptions);
                if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.Message))
                {
                    return parsed;
                }
            }
            catch (JsonException)
            {
                // Fall back to plain text error message when response is not JSON.
            }
        }

        var message = string.IsNullOrWhiteSpace(trimmed)
            ? $"API returned HTTP {statusCode}."
            : trimmed;

        return ApiResponse<T>.Fail(statusCode, "MSG-SYS-01", message);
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
