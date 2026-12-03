namespace ASM_System.Application.DTOs.Student;

public record StudentAssignmentListItemDto(
    long AssignmentId,
    long ClassId,
    string ClassCode,
    string SubjectName,
    string Title,
    string SubmissionType,
    decimal Weight,
    DateTime OpenAt,
    DateTime DueAt,
    string Status,
    bool Submitted,
    int VersionNo,
    decimal? FinalScore);

public record GroupMemberItemDto(
    long StudentId,
    string FullName,
    string Email);

public record StudentAssignmentGroupDto(
    long GroupId,
    string GroupName,
    List<GroupMemberItemDto> Members);

public record SubmissionInfoDto(
    int VersionNo,
    string? FileName,
    string TextNote,
    DateTime? SubmittedAt,
    decimal? FinalScore,
    string FinalFeedback);

public record StudentAssignmentDetailDto(
    long AssignmentId,
    long ClassId,
    string ClassCode,
    string SubjectName,
    string Title,
    string Description,
    string SubmissionType,
    decimal Weight,
    DateTime OpenAt,
    DateTime DueAt,
    string Status,
    string LecturerName,
    StudentAssignmentGroupDto? Group,
    SubmissionInfoDto? Submission,
    bool CanSubmit,
    string? CanSubmitReasonCode);

public record SubmitAssignmentResultDto(
    long AssignmentId,
    long GroupId,
    int VersionNo,
    string FileName,
    string TextNote,
    DateTime SubmittedAt);

public record StudentSubmissionRowDto(
    long AssignmentId,
    long GroupId,
    long ClassId,
    string ClassCode,
    string SubjectName,
    string AssignmentTitle,
    string SubmissionType,
    string GroupName,
    int VersionNo,
    string? FileName,
    DateTime? SubmittedAt,
    DateTime DueAt,
    decimal? FinalScore,
    string GradeStatus);

public record StudentSubmissionResultDto(
    long AssignmentId,
    long GroupId,
    string ClassCode,
    string SubjectName,
    string AssignmentTitle,
    string SubmissionType,
    decimal Weight,
    string GroupName,
    int VersionNo,
    string? FileName,
    string TextNote,
    DateTime? SubmittedAt,
    decimal? FinalScore,
    string Feedback,
    string? GraderName,
    DateTime? GradedAt,
    double? PeerAverageStars,
    int PeerReceivedVotes,
    int PeerExpectedVotes,
    List<string> ReceivedComments);

public record PeerEvaluationItemDto(
    long AssignmentId,
    long ClassId,
    long GroupId,
    string ClassCode,
    string AssignmentTitle,
    string GroupName,
    string AssignmentStatus,
    long TargetStudentId,
    string TargetFullName,
    string TargetEmail,
    int? CurrentStars,
    string CurrentComment,
    DateTime? SubmittedAt);

public record StudentAssignmentOptionDto(
    long AssignmentId,
    long GroupId,
    long ClassId,
    string ClassCode,
    string AssignmentTitle,
    string GroupName,
    DateTime DueAt);

public record SavePeerVoteRequestDto(
    long AssignmentId,
    long GroupId,
    long TargetStudentId,
    int Stars,
    string? Comment);

public record SavedPeerVoteDto(
    long VoteId,
    long AssignmentId,
    long GroupId,
    long TargetStudentId,
    int Stars,
    string Comment,
    DateTime UpdatedAt);

public record StudentPeerAggregateDto(
    double? AverageStars,
    int ReceivedVotes,
    int ExpectedVotes,
    List<string> Comments);
