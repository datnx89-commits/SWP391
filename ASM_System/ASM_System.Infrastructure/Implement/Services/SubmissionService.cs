using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer;
using ASM_System.Application.DTOs.Student;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ASM_System.Infrastructure.Implement.Services;

public class SubmissionService(
    AppDbContext db,
    IFileStorage fileStorage,
    IClock clock,
    IPeerVoteService peerVotes,
    IConfiguration configuration) : ISubmissionService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;
    private const int MaxTextNoteLength = 2000;
    private long MaxSubmissionBytes => configuration.GetValue("Storage:MaxSubmissionBytes", 500L * 1024 * 1024);

    // =========================================================================
    // STUDENT ASSIGNMENTS & SUBMISSION (API 1-4)
    // =========================================================================

    public async Task<ApiResponse<PagedResult<StudentAssignmentListItemDto>>> ListForStudentAsync(
        long studentId,
        long? classId,
        string? status,
        string? keyword,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken ct = default)
    {
        ValidatePagination(page, pageSize, Messages.SubInvalidFilter);

        var normalizedStatus = NormalizeOptional(status);
        if (normalizedStatus is not null && normalizedStatus is not ("OPEN" or "CLOSED"))
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubInvalidFilter);
        }

        if (classId.HasValue)
        {
            var enrolled = await db.ClassEnrollments.AnyAsync(
                ce => ce.ClassId == classId.Value
                      && ce.StudentId == studentId
                      && ce.EnrollmentStatus != "DROPPED",
                ct);
            if (!enrolled)
            {
                throw new AppException(StatusCodes.Status403Forbidden, Messages.AuthForbidden);
            }
        }

        var query = AssignmentAccess.ForStudent(db, studentId);

        if (classId.HasValue)
        {
            query = query.Where(a => a.ClassId == classId.Value);
        }

        if (normalizedStatus is not null)
        {
            query = query.Where(a => a.Status == normalizedStatus);
        }

        var trimmedKeyword = keyword?.Trim();
        if (!string.IsNullOrEmpty(trimmedKeyword))
        {
            query = query.Where(a =>
                a.Template.Title.Contains(trimmedKeyword)
                || a.Class.ClassCode.Contains(trimmedKeyword));
        }

        var totalItems = await query.LongCountAsync(ct);

        var pageRows = await query
            .OrderByDescending(a => a.DueAt)
            .ThenByDescending(a => a.AssignmentId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(a => new
            {
                a.AssignmentId,
                a.ClassId,
                a.Class.ClassCode,
                SubjectName = a.Class.Subject.SettingValue,
                a.Template.Title,
                a.Template.SubmissionType,
                a.Template.Weight,
                a.OpenAt,
                a.DueAt,
                a.Status,
                Sub = a.AssignmentGroups
                    .Where(ag => ag.Group.GroupMembers.Any(gm => gm.StudentId == studentId))
                    .Select(ag => new { ag.SubmissionVersionNo, ag.FinalScore, ag.GradedAt })
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        var items = pageRows.Select(r => new StudentAssignmentListItemDto(
            r.AssignmentId,
            r.ClassId,
            r.ClassCode,
            r.SubjectName,
            r.Title,
            r.SubmissionType,
            r.Weight,
            r.OpenAt,
            r.DueAt,
            r.Status,
            Submitted: r.Sub is { SubmissionVersionNo: > 0 },
            VersionNo: r.Sub?.SubmissionVersionNo ?? 0,
            FinalScore: r.Sub?.GradedAt != null ? r.Sub.FinalScore : null)).ToList();

        var paged = new PagedResult<StudentAssignmentListItemDto>
        {
            Items = items,
            Pagination = PaginationInfo.Create(page, pageSize, totalItems)
        };

        var msgCode = items.Count > 0 ? Messages.SubOk : Messages.SubAssignmentListEmpty;
        var msg = items.Count > 0 ? "Assignment list retrieved successfully." : Messages.Get(Messages.SubAssignmentListEmpty);
        return ApiResponse<PagedResult<StudentAssignmentListItemDto>>.Ok(paged, msgCode, msg);
    }

    public async Task<StudentAssignmentDetailDto> GetDetailForStudentAsync(
        long studentId,
        long assignmentId,
        CancellationToken ct = default)
    {
        var assignment = await AssignmentAccess.ForStudent(db, studentId)
            .Where(a => a.AssignmentId == assignmentId)
            .Select(a => new
            {
                a.AssignmentId,
                a.ClassId,
                a.Class.ClassCode,
                SubjectName = a.Class.Subject.SettingValue,
                a.Template.Title,
                a.Template.Description,
                a.Template.SubmissionType,
                a.Template.Weight,
                a.OpenAt,
                a.DueAt,
                a.Status,
                a.PublishedByTeacherId,
                LecturerName = a.Class.Teacher.FullName
            })
            .FirstOrDefaultAsync(ct);

        if (assignment is null)
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubNotFound);
        }

        var groupId = await AssignmentAccess.StudentGroupForAsync(db, studentId, assignmentId, ct);

        if (!groupId.HasValue && string.Equals(assignment.SubmissionType, "INDIVIDUAL", StringComparison.OrdinalIgnoreCase))
        {
            groupId = await EnsureSoloGroupAsync(studentId, assignment.ClassId, assignment.AssignmentId, assignment.PublishedByTeacherId, ct);
        }

        StudentAssignmentGroupDto? groupDto = null;
        SubmissionInfoDto? submissionDto = null;
        bool isGraded = false;

        if (groupId.HasValue)
        {
            var groupData = await db.Groups
                .Where(g => g.GroupId == groupId.Value)
                .Select(g => new
                {
                    g.GroupId,
                    g.GroupName,
                    Members = g.GroupMembers
                        .OrderBy(gm => gm.Student.FullName)
                        .Select(gm => new GroupMemberItemDto(gm.StudentId, gm.Student.FullName, gm.Student.Email))
                        .ToList()
                })
                .FirstOrDefaultAsync(ct);

            if (groupData is not null)
            {
                groupDto = new StudentAssignmentGroupDto(groupData.GroupId, groupData.GroupName, groupData.Members);
            }

            var ag = await db.AssignmentGroups
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.AssignmentId == assignmentId && x.GroupId == groupId.Value, ct);

            if (ag is not null)
            {
                isGraded = ag.GradedAt.HasValue || ag.FinalScore.HasValue;
                submissionDto = new SubmissionInfoDto(
                    ag.SubmissionVersionNo,
                    ag.OriginalFileName,
                    ag.TextNote,
                    ag.SubmittedAt,
                    ag.GradedAt.HasValue ? ag.FinalScore : null,
                    ag.GradedAt.HasValue ? ag.FinalFeedback : string.Empty);
            }
        }

        var (canSubmit, reasonCode) = EvaluateCanSubmit(assignment.Status, assignment.OpenAt, assignment.DueAt, groupDto is not null, isGraded);

        return new StudentAssignmentDetailDto(
            assignment.AssignmentId,
            assignment.ClassId,
            assignment.ClassCode,
            assignment.SubjectName,
            assignment.Title,
            assignment.Description,
            assignment.SubmissionType,
            assignment.Weight,
            assignment.OpenAt,
            assignment.DueAt,
            assignment.Status,
            assignment.LecturerName,
            groupDto,
            submissionDto,
            canSubmit,
            reasonCode);
    }

    public async Task<SubmitAssignmentResultDto> SubmitAsync(
        long studentId,
        long assignmentId,
        Stream? fileStream,
        string? originalFileName,
        long? declaredLength,
        string? textNote,
        CancellationToken ct = default)
    {
        var assignment = await AssignmentAccess.ForStudent(db, studentId)
            .Where(a => a.AssignmentId == assignmentId)
            .Select(a => new
            {
                a.AssignmentId,
                a.ClassId,
                a.OpenAt,
                a.DueAt,
                a.Status,
                a.PublishedByTeacherId,
                a.Template.SubmissionType
            })
            .FirstOrDefaultAsync(ct);

        if (assignment is null)
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubNotFound);
        }

        var now = clock.UtcNow;
        if (!string.Equals(assignment.Status, "OPEN", StringComparison.OrdinalIgnoreCase)
            || now < assignment.OpenAt
            || now > assignment.DueAt)
        {
            throw new AppException(StatusCodes.Status409Conflict, Messages.SubClosedOrExpired);
        }

        var normalizedNote = (textNote ?? string.Empty).Trim();
        if (normalizedNote.Length > MaxTextNoteLength)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubInvalidFilter, "Text note must not exceed 2000 characters.");
        }

        var groupId = await AssignmentAccess.StudentGroupForAsync(db, studentId, assignmentId, ct);
        if (!groupId.HasValue)
        {
            if (string.Equals(assignment.SubmissionType, "INDIVIDUAL", StringComparison.OrdinalIgnoreCase))
            {
                groupId = await EnsureSoloGroupAsync(studentId, assignment.ClassId, assignment.AssignmentId, assignment.PublishedByTeacherId, ct);
            }
            else
            {
                throw new AppException(StatusCodes.Status409Conflict, Messages.SubGroupRequired);
            }
        }

        var ag = await db.AssignmentGroups
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AssignmentId == assignmentId && x.GroupId == groupId.Value, ct)
            ?? throw new AppException(StatusCodes.Status409Conflict, Messages.SubInvalidGroup);

        if (ag.GradedAt.HasValue || ag.FinalScore.HasValue)
        {
            throw new AppException(StatusCodes.Status409Conflict, Messages.SubAlreadyGraded);
        }

        var hasNewFile = fileStream is not null && !string.IsNullOrWhiteSpace(originalFileName);
        if (!hasNewFile && ag.SubmissionVersionNo == 0)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubFileRequiredFirst);
        }

        string? newStorageKey = null;
        string? safeOriginalName = null;

        if (hasNewFile)
        {
            safeOriginalName = Path.GetFileName(originalFileName!.Trim());
            var ext = SubmissionFileValidator.ValidateExtension(safeOriginalName);
            if (declaredLength.HasValue)
            {
                SubmissionFileValidator.ValidateSize(declaredLength.Value, MaxSubmissionBytes);
            }

            await using var bounded = new BoundedReadStream(fileStream!, MaxSubmissionBytes);
            try
            {
                newStorageKey = await fileStorage.SaveAsync(bounded, ext, ct);
                if (ext == ".zip")
                {
                    await using var stored = fileStorage.OpenRead(newStorageKey);
                    SubmissionFileValidator.ValidateZipContent(stored);
                }
            }
            catch
            {
                if (newStorageKey is not null)
                {
                    fileStorage.Delete(newStorageKey);
                }
                throw;
            }
        }

        // Optimistic concurrency update on submission_version_no with 1 retry.
        string? oldKeyToDelete = null;
        int finalVersion = 0;
        string finalFileName = string.Empty;
        DateTime submittedAt = now;

        try
        {
            for (var attempt = 0; attempt < 2; attempt++)
            {
                var current = await db.AssignmentGroups
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.AssignmentId == assignmentId && x.GroupId == groupId.Value, ct)
                    ?? throw new AppException(StatusCodes.Status409Conflict, Messages.SubInvalidGroup);

                if (current.GradedAt.HasValue || current.FinalScore.HasValue)
                {
                    throw new AppException(StatusCodes.Status409Conflict, Messages.SubAlreadyGraded);
                }

                var nextVersion = current.SubmissionVersionNo + 1;
                var nextKey = newStorageKey ?? current.FileStorageKey!;
                var nextOriginalName = safeOriginalName ?? current.OriginalFileName!;
                submittedAt = DateTime.SpecifyKind(clock.UtcNow, DateTimeKind.Utc);

                var rows = await db.AssignmentGroups
                    .Where(x => x.AssignmentId == assignmentId
                                && x.GroupId == groupId.Value
                                && x.SubmissionVersionNo == current.SubmissionVersionNo
                                && x.GradedAt == null)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(x => x.SubmissionVersionNo, nextVersion)
                        .SetProperty(x => x.FileStorageKey, nextKey)
                        .SetProperty(x => x.OriginalFileName, nextOriginalName)
                        .SetProperty(x => x.TextNote, normalizedNote)
                        .SetProperty(x => x.SubmittedAt, submittedAt), ct);

                if (rows == 1)
                {
                    finalVersion = nextVersion;
                    finalFileName = nextOriginalName;
                    if (newStorageKey is not null && !string.IsNullOrWhiteSpace(current.FileStorageKey) && current.FileStorageKey != newStorageKey)
                    {
                        oldKeyToDelete = current.FileStorageKey;
                    }
                    break;
                }

                if (attempt == 1)
                {
                    throw new AppException(StatusCodes.Status409Conflict, Messages.SubAlreadyGraded);
                }
            }
        }
        catch
        {
            if (newStorageKey is not null)
            {
                fileStorage.Delete(newStorageKey);
            }
            throw;
        }

        if (oldKeyToDelete is not null)
        {
            fileStorage.Delete(oldKeyToDelete);
        }

        return new SubmitAssignmentResultDto(
            assignmentId,
            groupId.Value,
            finalVersion,
            finalFileName,
            normalizedNote,
            submittedAt);
    }

    public async Task<DownloadFileResult> OpenStudentFileAsync(
        long studentId,
        long assignmentId,
        CancellationToken ct = default)
    {
        var canAccess = await AssignmentAccess.ForStudent(db, studentId)
            .AnyAsync(a => a.AssignmentId == assignmentId, ct);
        if (!canAccess)
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubNotFound);
        }

        var groupId = await AssignmentAccess.StudentGroupForAsync(db, studentId, assignmentId, ct);
        if (!groupId.HasValue)
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubNoFileAttached);
        }

        var ag = await db.AssignmentGroups
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.AssignmentId == assignmentId && x.GroupId == groupId.Value, ct);

        if (ag is null || ag.SubmissionVersionNo == 0 || string.IsNullOrWhiteSpace(ag.FileStorageKey))
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubNoFileAttached);
        }

        if (!fileStorage.Exists(ag.FileStorageKey))
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubFileMissingOnServer);
        }

        var stream = fileStorage.OpenRead(ag.FileStorageKey);
        return new DownloadFileResult(stream, ag.OriginalFileName ?? "submission");
    }

    private async Task<long> EnsureSoloGroupAsync(
        long studentId,
        long classId,
        long assignmentId,
        long teacherId,
        CancellationToken ct)
    {
        var username = await db.Users
            .Where(u => u.UserId == studentId)
            .Select(u => u.Username)
            .FirstOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, Messages.SubNotFound);

        var soloName = $"SOLO-{username}";

        for (var attempt = 0; attempt < 2; attempt++)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            try
            {
                var group = await db.Groups
                    .FirstOrDefaultAsync(g => g.ClassId == classId && g.GroupName == soloName, ct);

                if (group is null)
                {
                    group = new Group
                    {
                        ClassId = classId,
                        GroupName = soloName,
                        CreatedByTeacherId = teacherId
                    };
                    db.Groups.Add(group);
                    await db.SaveChangesAsync(ct);
                }

                var isMember = await db.GroupMembers.AnyAsync(
                    gm => gm.GroupId == group.GroupId && gm.StudentId == studentId, ct);
                if (!isMember)
                {
                    db.GroupMembers.Add(new GroupMember
                    {
                        GroupId = group.GroupId,
                        StudentId = studentId,
                        AddedByTeacherId = teacherId
                    });
                    await db.SaveChangesAsync(ct);
                }

                var isLinked = await db.AssignmentGroups.AnyAsync(
                    ag => ag.AssignmentId == assignmentId && ag.GroupId == group.GroupId, ct);
                if (!isLinked)
                {
                    db.AssignmentGroups.Add(new AssignmentGroup
                    {
                        AssignmentId = assignmentId,
                        GroupId = group.GroupId,
                        SubmissionVersionNo = 0,
                        TextNote = string.Empty,
                        FinalFeedback = string.Empty
                    });
                    await db.SaveChangesAsync(ct);
                }

                await tx.CommitAsync(ct);
                return group.GroupId;
            }
            catch (DbUpdateException ex) when (attempt == 0 && IsSqlUniqueViolation(ex))
            {
                await tx.RollbackAsync(ct);
                db.ChangeTracker.Clear();
            }
        }

        var existingId = await AssignmentAccess.StudentGroupForAsync(db, studentId, assignmentId, ct);
        return existingId ?? throw new AppException(StatusCodes.Status409Conflict, Messages.SubInvalidGroup);
    }

    private (bool CanSubmit, string? ReasonCode) EvaluateCanSubmit(
        string status, DateTime openAt, DateTime dueAt, bool hasGroup, bool isGraded)
    {
        var now = clock.UtcNow;
        if (!string.Equals(status, "OPEN", StringComparison.OrdinalIgnoreCase) || now > dueAt)
        {
            return (false, Messages.SubWindowClosedReason);
        }

        if (now < openAt)
        {
            return (false, Messages.SubNotOpenYetReason);
        }

        if (!hasGroup)
        {
            return (false, Messages.SubGroupRequired);
        }

        if (isGraded)
        {
            return (false, Messages.SubAlreadyGraded);
        }

        return (true, null);
    }

    // =========================================================================
    // STUDENT SUBMISSION RESULTS (API 5-6)
    // =========================================================================

    public async Task<ApiResponse<PagedResult<StudentSubmissionRowDto>>> ListMyResultsAsync(
        long studentId,
        long? classId,
        string? gradeStatus,
        string? keyword,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken ct = default)
    {
        ValidatePagination(page, pageSize, Messages.SubInvalidFilter);

        var normalizedGrade = NormalizeGradeStatus(gradeStatus, Messages.SubInvalidFilter);

        var query = from ag in db.AssignmentGroups
                    join a in AssignmentAccess.ForStudent(db, studentId) on ag.AssignmentId equals a.AssignmentId
                    where ag.Group.GroupMembers.Any(gm => gm.StudentId == studentId)
                    select new
                    {
                        ag.AssignmentId,
                        ag.GroupId,
                        a.ClassId,
                        a.Class.ClassCode,
                        SubjectName = a.Class.Subject.SettingValue,
                        AssignmentTitle = a.Template.Title,
                        a.Template.SubmissionType,
                        ag.Group.GroupName,
                        ag.SubmissionVersionNo,
                        ag.OriginalFileName,
                        ag.SubmittedAt,
                        a.DueAt,
                        ag.FinalScore,
                        ag.GradedAt
                    };

        if (classId.HasValue)
        {
            query = query.Where(x => x.ClassId == classId.Value);
        }

        query = normalizedGrade switch
        {
            "GRADED" => query.Where(x => x.GradedAt != null),
            "PENDING" => query.Where(x => x.SubmissionVersionNo > 0 && x.GradedAt == null),
            "NOT_SUBMITTED" => query.Where(x => x.SubmissionVersionNo == 0),
            _ => query
        };

        var trimmedKeyword = keyword?.Trim();
        if (!string.IsNullOrEmpty(trimmedKeyword))
        {
            query = query.Where(x =>
                x.AssignmentTitle.Contains(trimmedKeyword)
                || x.ClassCode.Contains(trimmedKeyword));
        }

        var totalItems = await query.LongCountAsync(ct);

        var rows = await query
            .OrderByDescending(x => x.SubmittedAt ?? x.DueAt)
            .ThenByDescending(x => x.AssignmentId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = rows.Select(r => new StudentSubmissionRowDto(
            r.AssignmentId,
            r.GroupId,
            r.ClassId,
            r.ClassCode,
            r.SubjectName,
            r.AssignmentTitle,
            r.SubmissionType,
            r.GroupName,
            r.SubmissionVersionNo,
            r.OriginalFileName,
            r.SubmittedAt,
            r.DueAt,
            r.GradedAt.HasValue ? r.FinalScore : null,
            ComputeGradeStatus(r.SubmissionVersionNo, r.GradedAt))).ToList();

        var paged = new PagedResult<StudentSubmissionRowDto>
        {
            Items = items,
            Pagination = PaginationInfo.Create(page, pageSize, totalItems)
        };

        var msgCode = items.Count > 0 ? Messages.SubOk : Messages.SubListEmpty;
        var msg = items.Count > 0 ? "Submission list retrieved successfully." : Messages.Get(Messages.SubListEmpty);
        return ApiResponse<PagedResult<StudentSubmissionRowDto>>.Ok(paged, msgCode, msg);
    }

    public async Task<StudentSubmissionResultDto> GetMyResultAsync(
        long studentId,
        long assignmentId,
        CancellationToken ct = default)
    {
        var row = await (from ag in db.AssignmentGroups
                         join a in AssignmentAccess.ForStudent(db, studentId) on ag.AssignmentId equals a.AssignmentId
                         where ag.AssignmentId == assignmentId
                               && ag.Group.GroupMembers.Any(gm => gm.StudentId == studentId)
                         select new
                         {
                             ag.AssignmentId,
                             ag.GroupId,
                             a.Class.ClassCode,
                             SubjectName = a.Class.Subject.SettingValue,
                             AssignmentTitle = a.Template.Title,
                             a.Template.SubmissionType,
                             a.Template.Weight,
                             ag.Group.GroupName,
                             ag.SubmissionVersionNo,
                             ag.OriginalFileName,
                             ag.TextNote,
                             ag.SubmittedAt,
                             ag.FinalScore,
                             ag.FinalFeedback,
                             GraderName = ag.GradedByTeacher != null ? ag.GradedByTeacher.FullName : null,
                             ag.GradedAt
                         }).FirstOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, Messages.SubResultNotFound);

        var peer = await peerVotes.AggregateForStudentAsync(studentId, row.AssignmentId, row.GroupId, ct);

        return new StudentSubmissionResultDto(
            row.AssignmentId,
            row.GroupId,
            row.ClassCode,
            row.SubjectName,
            row.AssignmentTitle,
            row.SubmissionType,
            row.Weight,
            row.GroupName,
            row.SubmissionVersionNo,
            row.OriginalFileName,
            row.TextNote,
            row.SubmittedAt,
            row.GradedAt.HasValue ? row.FinalScore : null,
            row.GradedAt.HasValue ? row.FinalFeedback : string.Empty,
            row.GradedAt.HasValue ? row.GraderName : null,
            row.GradedAt,
            peer.AverageStars,
            peer.ReceivedVotes,
            peer.ExpectedVotes,
            peer.Comments);
    }

    // =========================================================================
    // LECTURER SUBMISSIONS & GRADING (API 10-14)
    // =========================================================================

    public async Task<ApiResponse<PagedResult<LecturerSubmissionRowDto>>> ListForLecturerAsync(
        long lecturerId,
        long? classId,
        long? assignmentId,
        string? gradeStatus,
        string? keyword,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken ct = default)
    {
        ValidatePagination(page, pageSize, Messages.LectSubInvalidFilter);
        var normalizedGrade = NormalizeGradeStatus(gradeStatus, Messages.LectSubInvalidFilter);
        await EnsureLecturerFilterOwnershipAsync(lecturerId, classId, assignmentId, ct);

        var query = BuildLecturerSubmissionsQuery(lecturerId, classId, assignmentId, normalizedGrade, keyword);
        var totalItems = await query.LongCountAsync(ct);

        var rows = await query
            .OrderByDescending(x => x.SubmittedAt ?? x.Assignment.DueAt)
            .ThenBy(x => x.AssignmentId)
            .ThenBy(x => x.GroupId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new
            {
                x.AssignmentId,
                x.GroupId,
                TemplateTitle = x.Assignment.Template.Title,
                x.Assignment.ClassId,
                x.Assignment.Class.ClassCode,
                SubjectName = x.Assignment.Class.Subject.SettingValue,
                x.Assignment.Template.SubmissionType,
                x.Group.GroupName,
                MemberNames = x.Group.GroupMembers
                    .OrderBy(gm => gm.Student.FullName)
                    .Select(gm => gm.Student.FullName)
                    .ToList(),
                x.SubmissionVersionNo,
                x.OriginalFileName,
                x.SubmittedAt,
                x.Assignment.DueAt,
                x.FinalScore,
                GradedByName = x.GradedByTeacher != null ? x.GradedByTeacher.FullName : null,
                x.GradedAt
            })
            .ToListAsync(ct);

        var items = rows.Select(r => new LecturerSubmissionRowDto(
            r.AssignmentId,
            r.GroupId,
            r.TemplateTitle,
            r.ClassId,
            r.ClassCode,
            r.SubjectName,
            r.SubmissionType,
            r.GroupName,
            r.MemberNames,
            r.SubmissionVersionNo,
            r.OriginalFileName,
            r.SubmittedAt,
            r.DueAt,
            r.FinalScore,
            r.GradedByName,
            r.GradedAt,
            ComputeGradeStatus(r.SubmissionVersionNo, r.GradedAt))).ToList();

        var paged = new PagedResult<LecturerSubmissionRowDto>
        {
            Items = items,
            Pagination = PaginationInfo.Create(page, pageSize, totalItems)
        };

        var msgCode = items.Count > 0 ? Messages.LectSubOk : Messages.LectSubListEmpty;
        var msg = items.Count > 0 ? "Submission list retrieved successfully." : Messages.Get(Messages.LectSubListEmpty);
        return ApiResponse<PagedResult<LecturerSubmissionRowDto>>.Ok(paged, msgCode, msg);
    }

    public async Task<SubmissionStatsDto> StatsForLecturerAsync(
        long lecturerId,
        long? classId,
        long? assignmentId,
        string? gradeStatus = null,
        string? keyword = null,
        CancellationToken ct = default)
    {
        var normalizedGrade = NormalizeGradeStatus(gradeStatus, Messages.LectSubInvalidFilter);
        await EnsureLecturerFilterOwnershipAsync(lecturerId, classId, assignmentId, ct);

        var rows = await BuildLecturerSubmissionsQuery(lecturerId, classId, assignmentId, normalizedGrade, keyword)
            .Select(x => new { x.SubmissionVersionNo, x.GradedAt, x.FinalScore })
            .ToListAsync(ct);

        var total = rows.Count;
        var submitted = rows.Count(r => r.SubmissionVersionNo > 0);
        var graded = rows.Count(r => r.GradedAt.HasValue);
        var pending = rows.Count(r => r.SubmissionVersionNo > 0 && !r.GradedAt.HasValue);
        var notSubmitted = rows.Count(r => r.SubmissionVersionNo == 0);
        var gradedScores = rows.Where(r => r.GradedAt.HasValue && r.FinalScore.HasValue).Select(r => r.FinalScore!.Value).ToList();
        decimal? avgScore = gradedScores.Count > 0 ? Math.Round(gradedScores.Average(), 2) : null;

        return new SubmissionStatsDto(total, submitted, graded, pending, notSubmitted, avgScore);
    }

    public async Task<LecturerSubmissionDetailDto> GetForLecturerAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        CancellationToken ct = default)
    {
        var row = await db.AssignmentGroups
            .Where(ag => ag.AssignmentId == assignmentId && ag.GroupId == groupId)
            .Select(ag => new
            {
                ag.AssignmentId,
                ag.GroupId,
                ag.Assignment.ClassId,
                ag.Assignment.Class.TeacherId,
                ag.Assignment.Class.ClassCode,
                SubjectName = ag.Assignment.Class.Subject.SettingValue,
                TemplateTitle = ag.Assignment.Template.Title,
                ag.Assignment.Template.Description,
                ag.Assignment.Template.SubmissionType,
                ag.Assignment.Template.Weight,
                ag.Assignment.OpenAt,
                ag.Assignment.DueAt,
                AssignmentStatus = ag.Assignment.Status,
                ag.Group.GroupName,
                Members = ag.Group.GroupMembers
                    .OrderBy(gm => gm.Student.FullName)
                    .Select(gm => new GroupMemberItemDto(gm.StudentId, gm.Student.FullName, gm.Student.Email))
                    .ToList(),
                ag.SubmissionVersionNo,
                ag.OriginalFileName,
                ag.TextNote,
                ag.SubmittedAt,
                ag.FinalScore,
                ag.FinalFeedback,
                GradedByName = ag.GradedByTeacher != null ? ag.GradedByTeacher.FullName : null,
                ag.GradedAt
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, Messages.LectSubNotFound);

        if (row.TeacherId != lecturerId)
        {
            throw new AppException(StatusCodes.Status403Forbidden, Messages.AuthForbidden);
        }

        return new LecturerSubmissionDetailDto(
            row.AssignmentId,
            row.GroupId,
            row.ClassId,
            row.ClassCode,
            row.SubjectName,
            row.TemplateTitle,
            row.Description,
            row.SubmissionType,
            row.Weight,
            row.OpenAt,
            row.DueAt,
            row.AssignmentStatus,
            row.GroupName,
            row.Members,
            row.SubmissionVersionNo,
            row.OriginalFileName,
            row.TextNote,
            row.SubmittedAt,
            row.FinalScore,
            row.FinalFeedback,
            row.GradedByName,
            row.GradedAt,
            ComputeGradeStatus(row.SubmissionVersionNo, row.GradedAt));
    }

    public async Task<DownloadFileResult> OpenLecturerFileAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        CancellationToken ct = default)
    {
        if (assignmentId <= 0 || groupId <= 0)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.LectSubMissingIds);
        }

        var row = await db.AssignmentGroups
            .Where(ag => ag.AssignmentId == assignmentId && ag.GroupId == groupId)
            .Select(ag => new
            {
                ag.Assignment.Class.TeacherId,
                ag.SubmissionVersionNo,
                ag.FileStorageKey,
                ag.OriginalFileName
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, Messages.LectSubNotFound);

        if (row.TeacherId != lecturerId)
        {
            throw new AppException(StatusCodes.Status403Forbidden, Messages.AuthForbidden);
        }

        if (row.SubmissionVersionNo == 0 || string.IsNullOrWhiteSpace(row.FileStorageKey))
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.LectSubNoFile);
        }

        if (!fileStorage.Exists(row.FileStorageKey))
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.LectSubFileMissing);
        }

        return new DownloadFileResult(fileStorage.OpenRead(row.FileStorageKey), row.OriginalFileName ?? "submission");
    }

    public async Task<LecturerSubmissionDetailDto> GradeAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        GradeSubmissionRequestDto request,
        CancellationToken ct = default)
    {
        if (!request.Score.HasValue)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.GradeScoreRequired);
        }

        var score = request.Score.Value;
        if (score < 0m || score > 10m || decimal.Round(score, 2) != score)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.GradeScoreOutOfRange);
        }

        var ag = await db.AssignmentGroups
            .Include(x => x.Assignment)
            .ThenInclude(a => a.Class)
            .FirstOrDefaultAsync(x => x.AssignmentId == assignmentId && x.GroupId == groupId, ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, Messages.LectSubNotFound);

        if (ag.Assignment.Class.TeacherId != lecturerId)
        {
            throw new AppException(StatusCodes.Status403Forbidden, Messages.AuthForbidden);
        }

        if (ag.SubmissionVersionNo == 0)
        {
            throw new AppException(StatusCodes.Status409Conflict, Messages.GradeNotSubmitted);
        }

        ag.FinalScore = score;
        ag.FinalFeedback = (request.Feedback ?? string.Empty).Trim();
        ag.GradedByTeacherId = lecturerId;
        ag.GradedAt = DateTime.SpecifyKind(clock.UtcNow, DateTimeKind.Utc);
        await db.SaveChangesAsync(ct);

        return await GetForLecturerAsync(lecturerId, assignmentId, groupId, ct);
    }

    private async System.Threading.Tasks.Task EnsureLecturerFilterOwnershipAsync(
        long lecturerId, long? classId, long? assignmentId, CancellationToken ct)
    {
        if (classId.HasValue)
        {
            var teacherId = await db.Classes
                .Where(c => c.ClassId == classId.Value)
                .Select(c => (long?)c.TeacherId)
                .FirstOrDefaultAsync(ct);
            if (teacherId.HasValue && teacherId.Value != lecturerId)
            {
                throw new AppException(StatusCodes.Status403Forbidden, Messages.AuthForbidden);
            }
        }

        if (assignmentId.HasValue)
        {
            var teacherId = await db.Assignments
                .Where(a => a.AssignmentId == assignmentId.Value)
                .Select(a => (long?)a.Class.TeacherId)
                .FirstOrDefaultAsync(ct);
            if (teacherId.HasValue && teacherId.Value != lecturerId)
            {
                throw new AppException(StatusCodes.Status403Forbidden, Messages.AuthForbidden);
            }
        }
    }

    private IQueryable<AssignmentGroup> BuildLecturerSubmissionsQuery(
        long lecturerId, long? classId, long? assignmentId, string normalizedGrade, string? keyword)
    {
        var query = from ag in db.AssignmentGroups
                    join a in AssignmentAccess.ForLecturer(db, lecturerId) on ag.AssignmentId equals a.AssignmentId
                    select ag;

        if (classId.HasValue)
        {
            query = query.Where(ag => ag.Assignment.ClassId == classId.Value);
        }

        if (assignmentId.HasValue)
        {
            query = query.Where(ag => ag.AssignmentId == assignmentId.Value);
        }

        query = normalizedGrade switch
        {
            "GRADED" => query.Where(ag => ag.GradedAt != null),
            "PENDING" => query.Where(ag => ag.SubmissionVersionNo > 0 && ag.GradedAt == null),
            "NOT_SUBMITTED" => query.Where(ag => ag.SubmissionVersionNo == 0),
            _ => query
        };

        var trimmedKeyword = keyword?.Trim();
        if (!string.IsNullOrEmpty(trimmedKeyword))
        {
            query = query.Where(ag =>
                ag.Assignment.Template.Title.Contains(trimmedKeyword)
                || ag.Group.GroupName.Contains(trimmedKeyword)
                || ag.Assignment.Class.ClassCode.Contains(trimmedKeyword));
        }

        return query;
    }

    private static string NormalizeGradeStatus(string? raw, string errorCode)
    {
        var norm = string.IsNullOrWhiteSpace(raw) ? "ALL" : raw.Trim().ToUpperInvariant();
        if (norm is not ("ALL" or "GRADED" or "PENDING" or "NOT_SUBMITTED"))
        {
            throw new AppException(StatusCodes.Status400BadRequest, errorCode);
        }
        return norm;
    }

    private static string ComputeGradeStatus(int versionNo, DateTime? gradedAt) =>
        gradedAt.HasValue ? "GRADED" : (versionNo > 0 ? "PENDING" : "NOT_SUBMITTED");

    private static void ValidatePagination(int page, int pageSize, string errorCode)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new AppException(StatusCodes.Status400BadRequest, errorCode);
        }
    }

    private static string? NormalizeOptional(string? raw) =>
        string.IsNullOrWhiteSpace(raw) ? null : raw.Trim().ToUpperInvariant();

    private static bool IsSqlUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2627 || sqlEx.Number == 2601);

    private sealed class BoundedReadStream(Stream inner, long maxBytes) : Stream
    {
        private long _totalRead;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => _totalRead; set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count)
        {
            var n = inner.Read(buffer, offset, count);
            CheckLimit(n);
            return n;
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            var n = await inner.ReadAsync(buffer, cancellationToken);
            CheckLimit(n);
            return n;
        }

        private void CheckLimit(int read)
        {
            _totalRead += read;
            if (_totalRead > maxBytes)
            {
                throw new AppException(StatusCodes.Status413PayloadTooLarge, Messages.SubFileTooLarge);
            }
        }
    }
}


