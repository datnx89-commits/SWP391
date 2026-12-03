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

namespace ASM_System.Infrastructure.Implement.Services;

public class PeerVoteService(AppDbContext db, IClock clock) : IPeerVoteService
{
    private const int DefaultPageSize = 10;
    private const int MaxPageSize = 50;
    private const int MaxCommentLength = 500;

    public async Task<ApiResponse<PagedResult<PeerEvaluationItemDto>>> ListForStudentAsync(
        long studentId,
        long? classId,
        long? assignmentId,
        string? status,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubInvalidFilter);
        }

        var normStatus = string.IsNullOrWhiteSpace(status) ? "ALL" : status.Trim().ToUpperInvariant();
        if (normStatus is not ("ALL" or "PENDING" or "COMPLETED"))
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubInvalidFilter);
        }

        // Eligible submitted GROUP assignments where current student is enrolled (not DROPPED) and in the group.
        var eligible = from ag in db.AssignmentGroups
                       join a in AssignmentAccess.ForStudent(db, studentId) on ag.AssignmentId equals a.AssignmentId
                       join selfGm in db.GroupMembers on new { ag.GroupId, StudentId = studentId } equals new { selfGm.GroupId, selfGm.StudentId }
                       join targetGm in db.GroupMembers on ag.GroupId equals targetGm.GroupId
                       where a.Template.SubmissionType == "GROUP"
                             && ag.SubmissionVersionNo >= 1
                             && targetGm.StudentId != studentId
                       join existing in db.Votes on new
                       {
                           ag.AssignmentId,
                           ag.GroupId,
                           StudentId = studentId,
                           TargetStudentId = targetGm.StudentId
                       } equals new
                       {
                           existing.AssignmentId,
                           existing.GroupId,
                           existing.StudentId,
                           existing.TargetStudentId
                       } into voteJoin
                       from v in voteJoin.DefaultIfEmpty()
                       select new
                       {
                           ag.AssignmentId,
                           a.ClassId,
                           ag.GroupId,
                           a.Class.ClassCode,
                           AssignmentTitle = a.Template.Title,
                           ag.Group.GroupName,
                           AssignmentStatus = a.Status,
                           TargetStudentId = targetGm.StudentId,
                           TargetFullName = targetGm.Student.FullName,
                           TargetEmail = targetGm.Student.Email,
                           CurrentStars = v != null ? (int?)v.Stars : null,
                           CurrentComment = v != null ? v.VoteComment : string.Empty,
                           ag.SubmittedAt
                       };

        if (classId.HasValue)
        {
            eligible = eligible.Where(x => x.ClassId == classId.Value);
        }

        if (assignmentId.HasValue)
        {
            eligible = eligible.Where(x => x.AssignmentId == assignmentId.Value);
        }

        eligible = normStatus switch
        {
            "PENDING" => eligible.Where(x => x.CurrentStars == null),
            "COMPLETED" => eligible.Where(x => x.CurrentStars != null),
            _ => eligible
        };

        var totalItems = await eligible.LongCountAsync(ct);

        var rows = await eligible
            .OrderByDescending(x => x.SubmittedAt)
            .ThenBy(x => x.AssignmentId)
            .ThenBy(x => x.TargetFullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        var items = rows.Select(r => new PeerEvaluationItemDto(
            r.AssignmentId,
            r.ClassId,
            r.GroupId,
            r.ClassCode,
            r.AssignmentTitle,
            r.GroupName,
            r.AssignmentStatus,
            r.TargetStudentId,
            r.TargetFullName,
            r.TargetEmail,
            r.CurrentStars,
            r.CurrentComment,
            r.SubmittedAt)).ToList();

        var paged = new PagedResult<PeerEvaluationItemDto>
        {
            Items = items,
            Pagination = PaginationInfo.Create(page, pageSize, totalItems)
        };

        var msgCode = items.Count > 0 ? Messages.PeerOk : Messages.PeerListEmpty;
        var msg = items.Count > 0 ? "Peer evaluation list retrieved successfully." : Messages.Get(Messages.PeerListEmpty);
        return ApiResponse<PagedResult<PeerEvaluationItemDto>>.Ok(paged, msgCode, msg);
    }

    public async Task<List<StudentAssignmentOptionDto>> AssignmentOptionsAsync(
        long studentId,
        long? classId,
        CancellationToken ct = default)
    {
        var query = from ag in db.AssignmentGroups
                    join a in AssignmentAccess.ForStudent(db, studentId) on ag.AssignmentId equals a.AssignmentId
                    join selfGm in db.GroupMembers on new { ag.GroupId, StudentId = studentId } equals new { selfGm.GroupId, selfGm.StudentId }
                    where a.Template.SubmissionType == "GROUP"
                          && ag.SubmissionVersionNo >= 1
                    select new
                    {
                        ag.AssignmentId,
                        ag.GroupId,
                        a.ClassId,
                        a.Class.ClassCode,
                        AssignmentTitle = a.Template.Title,
                        ag.Group.GroupName,
                        a.DueAt
                    };

        if (classId.HasValue)
        {
            query = query.Where(x => x.ClassId == classId.Value);
        }

        return await query
            .OrderByDescending(x => x.DueAt)
            .Select(x => new StudentAssignmentOptionDto(
                x.AssignmentId,
                x.GroupId,
                x.ClassId,
                x.ClassCode,
                x.AssignmentTitle,
                x.GroupName,
                x.DueAt))
            .ToListAsync(ct);
    }

    public async Task<SavedPeerVoteDto> UpsertAsync(
        long studentId,
        SavePeerVoteRequestDto request,
        CancellationToken ct = default)
    {
        if (request.TargetStudentId <= 0
            || request.TargetStudentId == studentId
            || request.Stars < 1
            || request.Stars > 5)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.PeerInvalidInput);
        }

        var normalizedComment = (request.Comment ?? string.Empty).Trim();
        if (normalizedComment.Length > MaxCommentLength)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.PeerCommentTooLong);
        }

        // Verify eligibility: enrolled non-DROPPED, assignment GROUP + OPEN/CLOSED, submitted (v >= 1), both in same group.
        var eligible = await (from ag in db.AssignmentGroups
                              join a in AssignmentAccess.ForStudent(db, studentId) on ag.AssignmentId equals a.AssignmentId
                              join selfGm in db.GroupMembers on new { ag.GroupId, StudentId = studentId } equals new { selfGm.GroupId, selfGm.StudentId }
                              join targetGm in db.GroupMembers on new { ag.GroupId, StudentId = request.TargetStudentId } equals new { targetGm.GroupId, targetGm.StudentId }
                              where ag.AssignmentId == request.AssignmentId
                                    && ag.GroupId == request.GroupId
                                    && a.Template.SubmissionType == "GROUP"
                                    && ag.SubmissionVersionNo >= 1
                              select ag.AssignmentId).AnyAsync(ct);

        if (!eligible)
        {
            throw new AppException(StatusCodes.Status409Conflict, Messages.PeerCannotEvaluate);
        }

        var now = DateTime.SpecifyKind(clock.UtcNow, DateTimeKind.Utc);

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var existing = await db.Votes.FirstOrDefaultAsync(
                v => v.AssignmentId == request.AssignmentId
                     && v.GroupId == request.GroupId
                     && v.StudentId == studentId
                     && v.TargetStudentId == request.TargetStudentId,
                ct);

            if (existing is not null)
            {
                existing.Stars = (byte)request.Stars;
                existing.VoteComment = normalizedComment;
                existing.UpdatedAt = now;
                await db.SaveChangesAsync(ct);
                return new SavedPeerVoteDto(
                    existing.VoteId,
                    existing.AssignmentId,
                    existing.GroupId,
                    existing.TargetStudentId,
                    existing.Stars,
                    existing.VoteComment,
                    existing.UpdatedAt);
            }

            var vote = new Vote
            {
                StudentId = studentId,
                TargetStudentId = request.TargetStudentId,
                AssignmentId = request.AssignmentId,
                GroupId = request.GroupId,
                Stars = (byte)request.Stars,
                VoteComment = normalizedComment,
                CreatedAt = now,
                UpdatedAt = now
            };
            db.Votes.Add(vote);

            try
            {
                await db.SaveChangesAsync(ct);
                return new SavedPeerVoteDto(
                    vote.VoteId,
                    vote.AssignmentId,
                    vote.GroupId,
                    vote.TargetStudentId,
                    vote.Stars,
                    vote.VoteComment,
                    vote.UpdatedAt);
            }
            catch (DbUpdateException ex) when (attempt == 0 && IsSqlUniqueViolation(ex))
            {
                db.ChangeTracker.Clear();
            }
        }

        throw new AppException(StatusCodes.Status409Conflict, Messages.PeerCannotEvaluate);
    }

    public async Task<StudentPeerAggregateDto> AggregateForStudentAsync(
        long studentId,
        long assignmentId,
        long groupId,
        CancellationToken ct = default)
    {
        var memberCount = await db.GroupMembers.CountAsync(gm => gm.GroupId == groupId, ct);
        var expectedVotes = Math.Max(0, memberCount - 1);

        var received = await db.Votes
            .AsNoTracking()
            .Where(v => v.AssignmentId == assignmentId && v.GroupId == groupId && v.TargetStudentId == studentId)
            .OrderByDescending(v => v.UpdatedAt)
            .Select(v => new { v.Stars, v.VoteComment })
            .ToListAsync(ct);

        double? average = received.Count > 0 ? Math.Round(received.Average(r => (double)r.Stars), 2) : null;
        var anonymousComments = received
            .Where(r => !string.IsNullOrWhiteSpace(r.VoteComment))
            .Select(r => r.VoteComment)
            .ToList();

        return new StudentPeerAggregateDto(average, received.Count, expectedVotes, anonymousComments);
    }

    public async Task<PeerEvaluationReportDto> ReportForLecturerAsync(
        long lecturerId,
        long assignmentId,
        long groupId,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken ct = default)
    {
        if (page < 1 || pageSize < 1 || pageSize > MaxPageSize)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.LectSubInvalidFilter);
        }

        var header = await db.AssignmentGroups
            .Where(ag => ag.AssignmentId == assignmentId && ag.GroupId == groupId)
            .Select(ag => new
            {
                ag.Assignment.Class.TeacherId,
                ag.Group.GroupName
            })
            .FirstOrDefaultAsync(ct)
            ?? throw new AppException(StatusCodes.Status404NotFound, Messages.LectSubNotFound);

        if (header.TeacherId != lecturerId)
        {
            throw new AppException(StatusCodes.Status403Forbidden, Messages.AuthForbidden);
        }

        var allMembers = await db.GroupMembers
            .Where(gm => gm.GroupId == groupId)
            .OrderBy(gm => gm.Student.FullName)
            .Select(gm => new { gm.StudentId, gm.Student.FullName, gm.Student.Email })
            .ToListAsync(ct);

        var allVotes = await db.Votes
            .AsNoTracking()
            .Where(v => v.AssignmentId == assignmentId && v.GroupId == groupId)
            .OrderByDescending(v => v.UpdatedAt)
            .Select(v => new { v.TargetStudentId, v.Stars, v.VoteComment })
            .ToListAsync(ct);

        var memberCount = allMembers.Count;
        var expectedPerMember = Math.Max(0, memberCount - 1);
        var totalExpected = memberCount * expectedPerMember;

        var pageMembers = allMembers
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m =>
            {
                var received = allVotes.Where(v => v.TargetStudentId == m.StudentId).ToList();
                double? avg = received.Count > 0 ? Math.Round(received.Average(v => (double)v.Stars), 2) : null;
                var comments = received
                    .Where(v => !string.IsNullOrWhiteSpace(v.VoteComment))
                    .Select(v => v.VoteComment)
                    .ToList();
                return new MemberEvaluationSummaryDto(
                    m.StudentId,
                    m.FullName,
                    m.Email,
                    avg,
                    received.Count,
                    expectedPerMember,
                    comments);
            })
            .ToList();

        return new PeerEvaluationReportDto(
            assignmentId,
            groupId,
            header.GroupName,
            memberCount,
            totalExpected,
            allVotes.Count,
            pageMembers,
            PaginationInfo.Create(page, pageSize, memberCount));
    }

    private static bool IsSqlUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sqlEx && (sqlEx.Number == 2627 || sqlEx.Number == 2601);
}
