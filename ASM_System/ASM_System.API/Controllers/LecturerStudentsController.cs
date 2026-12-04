using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Students;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

// TODO: Add [Authorize(Roles = "ROLE_LECTURER")] once JWT Bearer middleware is configured in Program.cs.
[ApiController]
[Route("api/v1/lecturer")]
public class LecturerStudentsController(
    ILecturerStudentService lecturerStudentService,
    ICurrentUserService currentUserService) : ControllerBase
{
    private static readonly string[] LecturerRoles = { "ROLE_LECTURER", "LECTURER", "Lecturer" };

    [HttpGet("students")]
    public async Task<ActionResult<ApiResponse<PagedResult<LecturerStudentListItemDto>>>> GetStudents(
        [FromQuery] LecturerStudentFilterDto filter,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerStudentService.GetStudentsAsync(
            auth.UserId,
            filter ?? new LecturerStudentFilterDto(),
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpGet("classes/{classId}/available-students")]
    public async Task<ActionResult<ApiResponse<AvailableStudentsResponseDto>>> GetAvailableStudents(
        [FromRoute] long classId,
        [FromQuery] string? keyword,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerStudentService.GetAvailableStudentsAsync(
            auth.UserId,
            classId,
            keyword,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPost("classes/{classId}/students")]
    public async Task<ActionResult<ApiResponse<AddStudentsToClassResultDto>>> AddStudentsToClass(
        [FromRoute] long classId,
        [FromBody] AddStudentsToClassRequestDto? request,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerStudentService.AddStudentsToClassAsync(
            auth.UserId,
            classId,
            request!,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPost("students/import")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<ApiResponse<StudentImportResultDto>>> ImportStudents(
        IFormFile? file,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        if (file is null)
        {
            return BadRequest("No Excel file was selected.");
        }

        await using var stream = file.OpenReadStream();
        var response = await lecturerStudentService.ImportStudentsAsync(
            auth.UserId,
            file.FileName,
            stream,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpGet("classes/{classId}/students/{studentId}")]
    public async Task<ActionResult<ApiResponse<LecturerStudentDetailDto>>> GetStudentDetail(
        [FromRoute] long classId,
        [FromRoute] long studentId,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerStudentService.GetStudentDetailAsync(
            auth.UserId,
            classId,
            studentId,
            cancellationToken);

        return ToActionResult(response);
    }

    [HttpPut("classes/{classId}/students/{studentId}")]
    public async Task<ActionResult<ApiResponse<LecturerStudentDetailDto>>> UpdateStudentEnrollment(
        [FromRoute] long classId,
        [FromRoute] long studentId,
        [FromBody] UpdateStudentEnrollmentRequestDto? request,
        CancellationToken cancellationToken)
    {
        var auth = currentUserService.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, auth.Message);
        }

        var response = await lecturerStudentService.UpdateStudentEnrollmentAsync(
            auth.UserId,
            classId,
            studentId,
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
