using ASM_System.Application.DTOs.Admin.Settings;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_ADMINISTRATOR")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/admin/settings")]
public class AdminSettingsController(
    IAdminSettingService settingService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private const string AdminRole = "ROLE_ADMINISTRATOR";

    /// <summary>
    /// UC-18: View, search, filter, and paginate system settings (ROLE_, SUBJECT_, SEMESTER_).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetSettings(
        [FromQuery] AdminSettingFilterDto filter,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await settingService.GetSettingsAsync(filter, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-20: Get detail of a single setting.
    /// </summary>
    [HttpGet("{settingId:long}")]
    public async Task<IActionResult> GetSettingDetail(
        long settingId,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await settingService.GetSettingDetailAsync(settingId, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-19: Create a new Subject or Semester setting.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateSetting(
        [FromBody] CreateSettingRequestDto request,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await settingService.CreateSettingAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-20: Update setting type, value, description, and status.
    /// </summary>
    [HttpPut("{settingId:long}")]
    public async Task<IActionResult> UpdateSetting(
        long settingId,
        [FromBody] UpdateSettingRequestDto request,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await settingService.UpdateSettingAsync(settingId, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-21: Activate or deactivate an existing system setting.
    /// </summary>
    [HttpPatch("{settingId:long}/status")]
    public async Task<IActionResult> ChangeSettingStatus(
        long settingId,
        [FromBody] UpdateSettingStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await settingService.ChangeSettingStatusAsync(settingId, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
