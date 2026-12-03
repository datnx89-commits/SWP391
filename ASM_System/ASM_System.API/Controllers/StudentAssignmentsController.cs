using System.Text;
using ASM_System.API.Infrastructure;
using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Student;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace ASM_System.API.Controllers;

[ApiController]
[Route("api/v1/student/assignments")]
public class StudentAssignmentsController(
    ISubmissionService submissionService,
    ICurrentUserService currentUser,
    IConfiguration configuration) : ControllerBase
{
    private static readonly string[] StudentRoles = ["ROLE_STUDENT", "STUDENT", "Student"];

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<StudentAssignmentListItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> List(
        [FromQuery] long? classId,
        [FromQuery] string? status,
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var response = await submissionService.ListForStudentAsync(auth.UserId, classId, status, keyword, page, pageSize, ct);
        return StatusCode(response.StatusCode, response);
    }

    [HttpGet("{assignmentId:long}")]
    [ProducesResponseType(typeof(ApiResponse<StudentAssignmentDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Detail([FromRoute] long assignmentId, CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var detail = await submissionService.GetDetailForStudentAsync(auth.UserId, assignmentId, ct);
        return Ok(ApiResponse<StudentAssignmentDetailDto>.Ok(detail, Messages.SubOk, "Assignment detail retrieved successfully."));
    }

    [HttpPost("{assignmentId:long}/submission")]
    [DisableFormValueModelBinding]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(535_000_000)] // 500 MB file + multipart overhead
    [ProducesResponseType(typeof(ApiResponse<SubmitAssignmentResultDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> Submit([FromRoute] long assignmentId, CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        if (!MediaTypeHeaderValue.TryParse(Request.ContentType, out var mediaType)
            || !mediaType.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubInvalidFilter, "Content-Type must be multipart/form-data.");
        }

        var boundary = HeaderUtilities.RemoveQuotes(mediaType.Boundary).Value;
        if (string.IsNullOrWhiteSpace(boundary))
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubInvalidFilter, "Missing multipart boundary.");
        }

        var maxBytes = configuration.GetValue("Storage:MaxSubmissionBytes", 500L * 1024 * 1024);
        var reader = new MultipartReader(boundary, Request.Body);

        string? originalFileName = null;
        string? textNote = null;
        FileStream? tempFileStream = null;
        long? fileLength = null;

        try
        {
            MultipartSection? section;
            while ((section = await reader.ReadNextSectionAsync(ct)) is not null)
            {
                if (!ContentDispositionHeaderValue.TryParse(section.ContentDisposition, out var cd))
                {
                    continue;
                }

                var fieldName = HeaderUtilities.RemoveQuotes(cd.Name).Value;
                var fileName = HeaderUtilities.RemoveQuotes(cd.FileNameStar).Value
                               ?? HeaderUtilities.RemoveQuotes(cd.FileName).Value;

                if (!string.IsNullOrEmpty(fileName) && string.Equals(fieldName, "file", StringComparison.OrdinalIgnoreCase))
                {
                    originalFileName = Path.GetFileName(fileName);
                    // Stream directly to auto-deleting temp file so 500 MB never buffers in RAM.
                    var tempPath = Path.Combine(Path.GetTempPath(), $"ams_upload_{Guid.NewGuid():N}.tmp");
                    tempFileStream = new FileStream(
                        tempPath,
                        FileMode.CreateNew,
                        FileAccess.ReadWrite,
                        FileShare.None,
                        bufferSize: 81920,
                        FileOptions.Asynchronous | FileOptions.DeleteOnClose);

                    var buffer = new byte[81920];
                    long copied = 0;
                    int read;
                    while ((read = await section.Body.ReadAsync(buffer, ct)) > 0)
                    {
                        copied += read;
                        if (copied > maxBytes)
                        {
                            throw new AppException(StatusCodes.Status413PayloadTooLarge, Messages.SubFileTooLarge);
                        }
                        await tempFileStream.WriteAsync(buffer.AsMemory(0, read), ct);
                    }

                    fileLength = copied;
                    tempFileStream.Position = 0;
                }
                else if (string.Equals(fieldName, "textNote", StringComparison.OrdinalIgnoreCase))
                {
                    using var sr = new StreamReader(section.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
                    textNote = await sr.ReadToEndAsync(ct);
                }
            }

            var result = await submissionService.SubmitAsync(
                auth.UserId,
                assignmentId,
                tempFileStream,
                originalFileName,
                fileLength,
                textNote,
                ct);

            return StatusCode(
                StatusCodes.Status201Created,
                ApiResponse<SubmitAssignmentResultDto>.Ok(result, Messages.SubSubmitted, Messages.Get(Messages.SubSubmitted), StatusCodes.Status201Created));
        }
        finally
        {
            if (tempFileStream is not null)
            {
                await tempFileStream.DisposeAsync();
            }
        }
    }

    [HttpGet("{assignmentId:long}/submission/file")]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object?>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadFile([FromRoute] long assignmentId, CancellationToken ct = default)
    {
        var auth = currentUser.AuthorizeRoles(StudentRoles);
        if (!auth.IsAuthorized)
        {
            return StatusCode(auth.StatusCode, ApiResponse<object?>.Fail(auth.StatusCode, auth.MessageCode, auth.Message));
        }

        var file = await submissionService.OpenStudentFileAsync(auth.UserId, assignmentId, ct);
        return File(file.Stream, "application/octet-stream", file.OriginalFileName);
    }
}
