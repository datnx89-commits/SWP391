using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Student;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;

namespace ASM_System.API.Controllers;

[ApiController]
[Route("api/v1/student/peer-votes")]
public class StudentPeerVotesController(
    IPeerVoteService peerVoteService,
    ICurrentUserService currentUser) : ControllerBase
{
    private static readonly string[] StudentRoles = ["ROLE_STUDENT", "STUDENT", "Student"];

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PeerEvaluationItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> List(
        [FromQuery] long? classId,
        [FromQuery] long? assignmentId,
        [FromQuery] string? status = "ALL",
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var response = await peerVoteService.ListForStudentAsync(auth.UserId, classId, assignmentId, status, page, pageSize, ct);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("assignment-options")]
    [ProducesResponseType(typeof(ApiResponse<List<StudentAssignmentOptionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> AssignmentOptions([FromQuery] long? classId, CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var options = await peerVoteService.AssignmentOptionsAsync(auth.UserId, classId, ct);
        return Ok(ApiResponse<List<StudentAssignmentOptionDto>>.Ok(options, Messages.PeerOk, "Assignment options retrieved successfully."));
    }

    [HttpPut]
    [ProducesResponseType(typeof(ApiResponse<SavedPeerVoteDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Upsert([FromBody] SavePeerVoteRequestDto request, CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var saved = await peerVoteService.UpsertAsync(auth.UserId, request, ct);
        return Ok(ApiResponse<SavedPeerVoteDto>.Ok(saved, Messages.PeerSaved, Messages.Get(Messages.PeerSaved)));
    }
}
