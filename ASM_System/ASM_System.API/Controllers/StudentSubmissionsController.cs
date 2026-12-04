using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Student;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

[ApiController]
[Route("api/v1/student/submissions")]
public class StudentSubmissionsController(
    ISubmissionService submissionService,
    ICurrentUserService currentUser) : ControllerBase
{
    private static readonly string[] StudentRoles = ["ROLE_STUDENT", "STUDENT", "Student"];

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<StudentSubmissionRowDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] long? classId,
        [FromQuery] string? gradeStatus = "ALL",
        [FromQuery] string? keyword = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var response = await submissionService.ListMyResultsAsync(auth.UserId, classId, gradeStatus, keyword, page, pageSize, ct);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{assignmentId:long}")]
    [ProducesResponseType(typeof(ApiResponse<StudentSubmissionResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Detail([FromRoute] long assignmentId, CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var result = await submissionService.GetMyResultAsync(auth.UserId, assignmentId, ct);
        return Ok(ApiResponse<StudentSubmissionResultDto>.Ok(result, Messages.SubOk, "Submission result retrieved successfully."));
    }
}
