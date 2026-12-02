using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Assignments;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_LECTURER")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/lecturer")]
public class LecturerAssignmentsController(
    ILecturerAssignmentService lecturerAssignmentService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private static readonly string[] LecturerRoles = { "ROLE_LECTURER", "LECTURER", "Lecturer" };

    [HttpGet("assignments")]
    public async Task<ActionResult<ApiResponse<PagedResult<LecturerAssignmentListItemDto>>>> GetAssignments(
        [FromQuery] LecturerAssignmentFilterDto filter,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerAssignmentService.GetAssignmentsAsync(
            auth.UserId,
            filter ?? new LecturerAssignmentFilterDto(),
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpGet("classes/{classId}/assignment-setup-options")]
    public async Task<ActionResult<ApiResponse<AssignmentSetupOptionsDto>>> GetSetupOptions(
        [FromRoute] long classId,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerAssignmentService.GetSetupOptionsAsync(
            auth.UserId,
            classId,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpGet("assignments/{assignmentId}")]
    public async Task<ActionResult<ApiResponse<LecturerAssignmentDetailDto>>> GetAssignmentDetail(
        [FromRoute] long assignmentId,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerAssignmentService.GetAssignmentDetailAsync(
            auth.UserId,
            assignmentId,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPost("assignments")]
    public async Task<ActionResult<ApiResponse<LecturerAssignmentDetailDto>>> CreateAssignment(
        [FromBody] CreateAssignmentRequestDto? request,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerAssignmentService.CreateAssignmentAsync(
            auth.UserId,
            request!,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPut("assignments/{assignmentId}")]
    public async Task<ActionResult<ApiResponse<LecturerAssignmentDetailDto>>> UpdateAssignment(
        [FromRoute] long assignmentId,
        [FromBody] UpdateAssignmentRequestDto? request,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerAssignmentService.UpdateAssignmentAsync(
            auth.UserId,
            assignmentId,
            request!,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPut("assignments/{assignmentId}/groups/members")]
    public async Task<ActionResult<ApiResponse<LecturerAssignmentDetailDto>>> UpdateDraftGroupMembers(
        [FromRoute] long assignmentId,
        [FromBody] UpdateDraftAssignmentGroupMembersRequestDto? request,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerAssignmentService.UpdateDraftGroupMembersAsync(
            auth.UserId,
            assignmentId,
            request!,
            cancellationToken);

        return ToActionResult(response);
    }

    private ActionResult<ApiResponse<T>> ToActionResult<T>(ApiResponse<T> response)
    {
        return response.Success
            ? StatusCode(response.StatusCode, response)
            : StatusCode(response.StatusCode, response.Message);
    }
}
