using ASM_System.Application.DTOs.Admin.Classes;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_ADMINISTRATOR")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/admin/classes")]
public class AdminClassesController(
    IAdminClassService classService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private const string AdminRole = "ROLE_ADMINISTRATOR";

    /// <summary>
    /// UC-14 (Admin scope): View, search, filter, and paginate all classes in the system.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetClasses(
        [FromQuery] AdminClassFilterDto filter,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await classService.GetClassesAsync(filter, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Form dropdown options: subjects, semesters, active lecturers, and valid class statuses.
    /// </summary>
    [HttpGet("options")]
    public async Task<IActionResult> GetFormOptions(
        [FromQuery] bool includeInactive = false,
        CancellationToken cancellationToken = default)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await classService.GetFormOptionsAsync(includeInactive, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-15 (Admin scope): View detail of a class.
    /// </summary>
    [HttpGet("{classId:long}")]
    public async Task<IActionResult> GetClassDetail(
        long classId,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await classService.GetClassDetailAsync(classId, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-16: Create a new class with subject, semester, active lecturer, capacity, and status.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateClass(
        [FromBody] CreateAdminClassRequestDto request,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await classService.CreateClassAsync(request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// UC-17: Update an existing class.
    /// </summary>
    [HttpPut("{classId:long}")]
    public async Task<IActionResult> UpdateClass(
        long classId,
        [FromBody] UpdateAdminClassRequestDto request,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        var result = await classService.UpdateClassAsync(classId, request, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// SRS 13.3: Bulk import classes from an Excel workbook (.xlsx / .xls).
    /// </summary>
    [HttpPost("import")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportClasses(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var access = currentUserService.AuthorizeRoles(AdminRole);
        if (!access.IsAuthorized)
        {
            return StatusCode(access.StatusCode, ApiResponse<object?>.Fail(access.StatusCode, access.MessageCode, access.Message));
        }

        if (file is null || file.Length == 0)
        {
            return StatusCode(400, ApiResponse<ClassImportResultDto>.Fail(400, "MSG-CLASS-06", "No Excel file was selected."));
        }

        await using var stream = file.OpenReadStream();
        var result = await classService.ImportClassesFromExcelAsync(stream, file.FileName, cancellationToken);
        return StatusCode(result.StatusCode, result);
    }
}
