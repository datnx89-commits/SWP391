using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Groups;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_LECTURER")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/lecturer")]
public class LecturerGroupsController(
    ILecturerGroupService lecturerGroupService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private static readonly string[] LecturerRoles = { "ROLE_LECTURER", "LECTURER", "Lecturer" };

    [HttpGet("groups")]
    public async Task<ActionResult<ApiResponse<PagedResult<LecturerGroupListItemDto>>>> GetGroups(
        [FromQuery] LecturerGroupFilterDto filter,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerGroupService.GetGroupsAsync(
            auth.UserId,
            filter ?? new LecturerGroupFilterDto(),
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpGet("classes/{classId}/group-setup-options")]
    public async Task<ActionResult<ApiResponse<LecturerGroupDetailDto>>> GetCreateGroupSetup(
        [FromRoute] long classId,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerGroupService.GetCreateGroupSetupAsync(
            auth.UserId,
            classId,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpGet("groups/{groupId}")]
    public async Task<ActionResult<ApiResponse<LecturerGroupDetailDto>>> GetGroupDetail(
        [FromRoute] long groupId,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerGroupService.GetGroupDetailAsync(
            auth.UserId,
            groupId,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPost("groups")]
    public async Task<ActionResult<ApiResponse<LecturerGroupDetailDto>>> CreateGroup(
        [FromBody] CreateLecturerGroupRequestDto? request,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerGroupService.CreateGroupAsync(
            auth.UserId,
            request!,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPut("groups/{groupId}")]
    public async Task<ActionResult<ApiResponse<LecturerGroupDetailDto>>> UpdateGroup(
        [FromRoute] long groupId,
        [FromBody] UpdateLecturerGroupRequestDto? request,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerGroupService.UpdateGroupAsync(
            auth.UserId,
            groupId,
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
