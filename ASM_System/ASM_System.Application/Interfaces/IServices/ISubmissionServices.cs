using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer;
using ASM_System.Application.DTOs.Student;

namespace ASM_System.Application.Interfaces.IServices;

public record DownloadFileResult(Stream Stream, string OriginalFileName);

public interface ISubmissionService
{
    // Student assignments & submissions (API 1-6)
    Task<ApiResponse<PagedResult<StudentAssignmentListItemDto>>> ListForStudentAsync(
        long studentId,
        long? classId,
        string? status,
        string? keyword,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default);

    Task<StudentAssignmentDetailDto> GetDetailForStudentAsync(
        long studentId,
        long assignmentId,
        CancellationToken ct = default);

    Task<SubmitAssignmentResultDto> SubmitAsync(
        long studentId,
        long assignmentId,
        Stream? fileStream,
        string? originalFileName,
        long? declaredLength,
        string? textNote,
        CancellationToken ct = default);

    Task<DownloadFileResult> OpenStudentFileAsync(
        long studentId,
        long assignmentId,
        CancellationToken ct = default);

    Task<ApiResponse<PagedResult<StudentSubmissionRowDto>>> ListMyResultsAsync(
        long studentId,
        long? classId,
        string? gradeStatus,
        string? keyword,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default);

    Task<StudentSubmissionResultDto> GetMyResultAsync(
        long studentId,
        long assignmentId,
        CancellationToken ct = default);

    // Lecturer submissions & grading (API 10-14)
    Task<ApiResponse<PagedResult<LecturerSubmissionRowDto>>> ListForLecturerAsync(
        long lecturerId,
        long? classId,
        long? assignmentId,
        string? gradeStatus,
        string? keyword,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default);

    Task<SubmissionStatsDto> StatsForLecturerAsync(
        long lecturerId,
        long? classId,
        long? assignmentId,
        string? gradeStatus = null,
        string? keyword = null,
        CancellationToken ct = default);

    Task<LecturerSubmissionDetailDto> GetForLecturerAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        CancellationToken ct = default);

    Task<DownloadFileResult> OpenLecturerFileAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        CancellationToken ct = default);

    Task<LecturerSubmissionDetailDto> GradeAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        GradeSubmissionRequestDto request,
        CancellationToken ct = default);
}

public interface IPeerVoteService
{
    Task<ApiResponse<PagedResult<PeerEvaluationItemDto>>> ListForStudentAsync(
        long studentId,
        long? classId,
        long? assignmentId,
        string? status,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default);

    Task<List<StudentAssignmentOptionDto>> AssignmentOptionsAsync(
        long studentId,
        long? classId,
        CancellationToken ct = default);

    Task<SavedPeerVoteDto> UpsertAsync(
        long studentId,
        SavePeerVoteRequestDto request,
        CancellationToken ct = default);

    Task<StudentPeerAggregateDto> AggregateForStudentAsync(
        long studentId,
        long assignmentId,
        long groupId,
        CancellationToken ct = default);

    Task<PeerEvaluationReportDto> ReportForLecturerAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        int page = 1,
        int pageSize = 10,
        CancellationToken ct = default);
}
