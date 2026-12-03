namespace ASM_System.Application.Common;

public static class Messages
{
    // Global auth & system
    public const string AuthUnauthorized = "MSG-AUTH-01";
    public const string AuthForbidden = "MSG-AUTH-02";
    public const string SysError = "MSG-SYS-01";

    // Student assignments & submissions (API 1-6)
    public const string SubOk = "MSG-SUB-00";
    public const string SubNotFound = "MSG-SUB-07";
    public const string SubInvalidGroup = "MSG-SUB-09";
    public const string SubClosedOrExpired = "MSG-SUB-10";
    public const string SubFileTooLarge = "MSG-SUB-11";
    public const string SubFileTypeNotAllowed = "MSG-SUB-12";
    public const string SubZipContainsExe = "MSG-SUB-13";
    public const string SubStoragePathError = "MSG-SUB-14";
    public const string SubSubmitted = "MSG-SUB-15";
    public const string SubNoFileAttached = "MSG-SUB-17";
    public const string SubStorageUnavailable = "MSG-SUB-18";
    public const string SubFileMissingOnServer = "MSG-SUB-19";
    public const string SubResultNotFound = "MSG-SUB-20";
    public const string SubWindowClosedReason = "MSG-SUB-23";
    public const string SubGroupRequired = "MSG-SUB-24";
    public const string SubListEmpty = "MSG-SUB-25";
    public const string SubNotOpenYetReason = "MSG-SUB-26";
    public const string SubAssignmentListEmpty = "MSG-SUB-27";
    public const string SubAlreadyGraded = "MSG-SUB-28";
    public const string SubFileRequiredFirst = "MSG-SUB-29";
    public const string SubInvalidFilter = "MSG-SUB-30";

    // Peer evaluations (API 7-9, 15)
    public const string PeerOk = "MSG-PEER-00";
    public const string PeerSaved = "MSG-PEER-01";
    public const string PeerInvalidInput = "MSG-PEER-02";
    public const string PeerCannotEvaluate = "MSG-PEER-03";
    public const string PeerListEmpty = "MSG-PEER-04";
    public const string PeerCommentTooLong = "MSG-PEER-05";

    // Lecturer submissions & grading (API 10-14)
    public const string LectSubOk = "MSG-SUB-LECT-00";
    public const string LectSubMissingIds = "MSG-SUB-LECT-01";
    public const string LectSubNoFile = "MSG-SUB-LECT-02";
    public const string LectSubFileMissing = "MSG-SUB-LECT-03";
    public const string LectSubListEmpty = "MSG-SUB-LECT-04";
    public const string LectSubInvalidFilter = "MSG-SUB-LECT-05";
    public const string LectSubNotFound = "MSG-SUB-LECT-06";

    public const string GradeScoreRequired = "MSG-GRADE-01";
    public const string GradeScoreOutOfRange = "MSG-GRADE-02";
    public const string GradeSaved = "MSG-GRADE-03";
    public const string GradeSaveFailed = "MSG-GRADE-04";
    public const string GradeNotSubmitted = "MSG-GRADE-05";

    private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
    {
        [AuthUnauthorized] = "Unauthorized. Token is missing, invalid, or expired.",
        [AuthForbidden] = "Access denied. You do not have permission to access this resource.",
        [SysError] = "An unexpected error occurred. Please try again later.",

        [SubOk] = "Request completed successfully.",
        [SubNotFound] = "Assignment not found or access denied.",
        [SubInvalidGroup] = "Nhóm nộp bài không hợp lệ.",
        [SubClosedOrExpired] = "Bài tập này đã quá hạn nộp hoặc đã đóng, không thể nộp thêm!",
        [SubFileTooLarge] = "File vượt quá dung lượng tối đa 500 MB.",
        [SubFileTypeNotAllowed] = "Định dạng file không được hỗ trợ.",
        [SubZipContainsExe] = "File ZIP không được chứa file .exe.",
        [SubStoragePathError] = "Không thể xác định thư mục lưu file.",
        [SubSubmitted] = "Bài làm đã được nộp / cập nhật thành công!",
        [SubNoFileAttached] = "Bài nộp hiện tại không có file đính kèm.",
        [SubStorageUnavailable] = "Submission storage is unavailable.",
        [SubFileMissingOnServer] = "Không tìm thấy file bài nộp trên máy chủ.",
        [SubResultNotFound] = "Submission not found or access denied.",
        [SubWindowClosedReason] = "Assignment is closed or past due date.",
        [SubGroupRequired] = "A group must be assigned before submitting.",
        [SubListEmpty] = "No submission records match the selected filters.",
        [SubNotOpenYetReason] = "Assignment is not open yet.",
        [SubAssignmentListEmpty] = "No assignments found for the selected filters.",
        [SubAlreadyGraded] = "Submission has already been graded and can no longer be changed.",
        [SubFileRequiredFirst] = "A file is required for the first submission.",
        [SubInvalidFilter] = "Invalid filter or pagination parameters.",

        [PeerOk] = "Peer evaluation data retrieved successfully.",
        [PeerSaved] = "Member evaluation saved successfully.",
        [PeerInvalidInput] = "Please select a valid member and a rating from 1 to 5.",
        [PeerCannotEvaluate] = "This member cannot be evaluated for the selected assignment.",
        [PeerListEmpty] = "No submitted group assignments match the selected filters.",
        [PeerCommentTooLong] = "Comment must not exceed 500 characters.",

        [LectSubOk] = "Submission data retrieved successfully.",
        [LectSubMissingIds] = "Missing submission identifiers.",
        [LectSubNoFile] = "No submission file is available for this group.",
        [LectSubFileMissing] = "Submission file was not found on the server.",
        [LectSubListEmpty] = "No submission records match the selected filters.",
        [LectSubInvalidFilter] = "Invalid filter or pagination parameters.",
        [LectSubNotFound] = "Submission record was not found.",

        [GradeScoreRequired] = "Score is required.",
        [GradeScoreOutOfRange] = "Score must be a number between 0.0 and 10.0.",
        [GradeSaved] = "Grade and feedback submitted successfully.",
        [GradeSaveFailed] = "Failed to submit grade and feedback.",
        [GradeNotSubmitted] = "Cannot grade a group that has not submitted."
    };

    public static string Get(string code) =>
        Texts.TryGetValue(code, out var text) ? text : code;
}
