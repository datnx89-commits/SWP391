using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_LECTURER")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/lecturer/classes")]
public class LecturerClassesController(
    ILecturerClassService lecturerClassService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private static readonly string[] LecturerRoles = { "ROLE_LECTURER", "LECTURER", "Lecturer" };

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<LecturerClassListItemDto>>>> GetClasses(
        [FromQuery] LecturerClassFilterDto filter,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(
                auth.StatusCode,
                ApiResponse<PagedResult<LecturerClassListItemDto>>.Fail(
                    auth.StatusCode,
                    auth.MessageCode,
                    auth.Message));
        }

        var response = await lecturerClassService.GetClassesAsync(
            auth.UserId,
            filter,
            cancellationToken);

        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{classId:long}")]
    public async Task<ActionResult<ApiResponse<LecturerClassDetailDto>>> GetClassDetail(
        [FromRoute] long classId,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(
                auth.StatusCode,
                ApiResponse<LecturerClassDetailDto>.Fail(
                    auth.StatusCode,
                    auth.MessageCode,
                    auth.Message));
        }

        var response = await lecturerClassService.GetClassDetailAsync(
            auth.UserId,
            classId,
            cancellationToken);

        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("semesters")]
    public async Task<ActionResult<ApiResponse<List<SemesterOptionDto>>>> GetActiveSemesters(
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(
                auth.StatusCode,
                ApiResponse<List<SemesterOptionDto>>.Fail(
                    auth.StatusCode,
                    auth.MessageCode,
                    auth.Message));
        }

        var response = await lecturerClassService.GetActiveSemestersAsync(cancellationToken);
        return StatusCode(response.StatusCode, response);
    }
}
