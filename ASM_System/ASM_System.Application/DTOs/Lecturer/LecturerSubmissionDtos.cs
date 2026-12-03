using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Student;

namespace ASM_System.Application.DTOs.Lecturer;

public record LecturerSubmissionRowDto(
    long AssignmentId,
    long GroupId,
    string TemplateTitle,
    long ClassId,
    string ClassCode,
    string SubjectName,
    string SubmissionType,
    string GroupName,
    List<string> MemberNames,
    int SubmissionVersionNo,
    string? OriginalFileName,
    DateTime? SubmittedAt,
    DateTime DueAt,
    decimal? FinalScore,
    string? GradedByName,
    DateTime? GradedAt,
    string GradeStatus);

public record SubmissionStatsDto(
    int Total,
    int Submitted,
    int Graded,
    int Pending,
    int NotSubmitted,
    decimal? AverageScore);

public record LecturerSubmissionDetailDto(
    long AssignmentId,
    long GroupId,
    long ClassId,
    string ClassCode,
    string SubjectName,
    string TemplateTitle,
    string Description,
    string SubmissionType,
    decimal Weight,
    DateTime OpenAt,
    DateTime DueAt,
    string AssignmentStatus,
    string GroupName,
    List<GroupMemberItemDto> Members,
    int SubmissionVersionNo,
    string? OriginalFileName,
    string TextNote,
    DateTime? SubmittedAt,
    decimal? FinalScore,
    string FinalFeedback,
    string? GradedByName,
    DateTime? GradedAt,
    string GradeStatus);

public record GradeSubmissionRequestDto(
    decimal? Score,
    string? Feedback);

public record MemberEvaluationSummaryDto(
    long StudentId,
    string FullName,
    string Email,
    double? AverageStars,
    int ReceivedVotes,
    int ExpectedVotes,
    List<string> Comments);

public record PeerEvaluationReportDto(
    long AssignmentId,
    long GroupId,
    string GroupName,
    int MemberCount,
    int ExpectedVotes,
    int ReceivedVotes,
    List<MemberEvaluationSummaryDto> Items,
    PaginationInfo Pagination);
