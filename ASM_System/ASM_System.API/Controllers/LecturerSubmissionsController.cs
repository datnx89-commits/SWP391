using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

[ApiController]
[Route("api/v1/lecturer/submissions")]
public class LecturerSubmissionsController(
    ISubmissionService submissionService,
    IPeerVoteService peerVoteService,
    ICurrentUserService currentUser) : ControllerBase
{
    private static readonly string[] LecturerRoles = ["ROLE_LECTURER", "LECTURER", "Lecturer"];

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LecturerSubmissionRowDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] long? classId,
        [FromQuery] long? assignmentId,
        [FromQuery] string? gradeStatus = "ALL",
        [FromQuery] string? keyword = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var response = await submissionService.ListForLecturerAsync(auth.UserId, classId, assignmentId, gradeStatus, keyword, page, pageSize, ct);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("stats")]
    [ProducesResponseType(typeof(ApiResponse<SubmissionStatsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> Stats(
        [FromQuery] long? classId,
        [FromQuery] long? assignmentId,
        [FromQuery] string? gradeStatus = "ALL",
        [FromQuery] string? keyword = null,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var stats = await submissionService.StatsForLecturerAsync(auth.UserId, classId, assignmentId, gradeStatus, keyword, ct);
        return Ok(ApiResponse<SubmissionStatsDto>.Ok(stats, Messages.LectSubOk, "Submission statistics retrieved successfully."));
    }

    [HttpGet("{assignmentId:long}/{groupId:long}")]
    [ProducesResponseType(typeof(ApiResponse<LecturerSubmissionDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Detail(
        [FromRoute] long assignmentId,
        [FromRoute] long groupId,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var detail = await submissionService.GetForLecturerAsync(auth.UserId, assignmentId, groupId, ct);
        return Ok(ApiResponse<LecturerSubmissionDetailDto>.Ok(detail, Messages.LectSubOk, "Submission detail retrieved successfully."));
    }

    [HttpGet("{assignmentId:long}/{groupId:long}/file")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadFile(
        [FromRoute] long assignmentId,
        [FromRoute] long groupId,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var file = await submissionService.OpenLecturerFileAsync(auth.UserId, assignmentId, groupId, ct);
        return File(file.Stream, "application/octet-stream", file.OriginalFileName);
    }

    [HttpPut("{assignmentId:long}/{groupId:long}/grade")]
    [ProducesResponseType(typeof(ApiResponse<LecturerSubmissionDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Grade(
        [FromRoute] long assignmentId,
        [FromRoute] long groupId,
        [FromBody] GradeSubmissionRequestDto request,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var updated = await submissionService.GradeAsync(auth.UserId, assignmentId, groupId, request, ct);
        return Ok(ApiResponse<LecturerSubmissionDetailDto>.Ok(updated, Messages.GradeSaved, Messages.Get(Messages.GradeSaved)));
    }

    [HttpGet("{assignmentId:long}/{groupId:long}/peer-evaluations")]
    [ProducesResponseType(typeof(ApiResponse<PeerEvaluationReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PeerEvaluations(
        [FromRoute] long assignmentId,
        [FromRoute] long groupId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(LecturerRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var report = await peerVoteService.ReportForLecturerAsync(auth.UserId, assignmentId, groupId, page, pageSize, ct);
        return Ok(ApiResponse<PeerEvaluationReportDto>.Ok(report, Messages.PeerOk, "Peer evaluation report retrieved successfully."));
    }
}
