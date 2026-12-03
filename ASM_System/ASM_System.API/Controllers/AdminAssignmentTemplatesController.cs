using ASM_System.Application.DTOs.Admin.AssignmentTemplates;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_ADMINISTRATOR")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/admin/assignment-templates")]
public class AdminAssignmentTemplatesController(
    IAdminAssignmentTemplateService templateService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private const string AdminRole = "ROLE_ADMINISTRATOR";

    /// <summary>
    /// UC-22: View, search, filter by subject, and paginate assignment templates (default 8/page).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetTemplates(
        [FromQuery] AdminTemplateFilterDto filter,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await templateService.GetTemplatesAsync(filter, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Form dropdown options: subjects and allowed submission types.
    /// </summary>
    [HttpGet("options")]
    public async Task<IActionResult> GetFormOptions(
        [FromQuery] bool includeInactiveSubjects = false,
        CancellationToken cancellationToken = default)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await templateService.GetFormOptionsAsync(includeInactiveSubjects, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-24: Get detail of an assignment template.
    /// </summary>
    [HttpGet("{templateId:long}")]
    public async Task<IActionResult> GetTemplateDetail(
        long templateId,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await templateService.GetTemplateDetailAsync(templateId, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-23: Create a reusable assignment template for a subject.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateTemplate(
        [FromBody] CreateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await templateService.CreateTemplateAsync(access.UserId, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-24: Update an existing assignment template.
    /// </summary>
    [HttpPut("{templateId:long}")]
    public async Task<IActionResult> UpdateTemplate(
        long templateId,
        [FromBody] UpdateAssignmentTemplateRequestDto request,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await templateService.UpdateTemplateAsync(templateId, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-25: Delete an assignment template if not referenced by any class assignment.
    /// </summary>
    [HttpDelete("{templateId:long}")]
    public async Task<IActionResult> DeleteTemplate(
        long templateId,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await templateService.DeleteTemplateAsync(templateId, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
