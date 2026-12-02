using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Dashboard;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_LECTURER")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/lecturer/dashboard")]
public class LecturerDashboardController(
    ILecturerDashboardService lecturerDashboardService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private static readonly string[] LecturerRoles = { "ROLE_LECTURER", "LECTURER", "Lecturer" };

    [HttpGet]
    public async Task<ActionResult<ApiResponse<LecturerDashboardDto>>> GetDashboard(
        [FromQuery] long? semesterId,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(
                auth.StatusCode,
                ApiResponse<LecturerDashboardDto>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var response = await lecturerDashboardService.GetDashboardAsync(
            auth.UserId,
            semesterId,
            cancellationToken);

        return StatusCode(response.StatusCode, response);
    }
}
