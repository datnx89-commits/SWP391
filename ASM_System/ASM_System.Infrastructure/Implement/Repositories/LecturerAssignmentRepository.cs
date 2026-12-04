using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Repositories;

public class LecturerAssignmentRepository(AppDbContext context) : ILecturerAssignmentRepository
{
    private const string OpenStatus = "OPEN";
    private const string ClosedStatus = "CLOSED";
    private const string ActiveStatus = "ACTIVE";
    private const string EnrolledStatus = "ENROLLED";
    private const string GroupSubmissionType = "GROUP";

    public async System.Threading.Tasks.Task CloseExpiredOpenAssignmentsAsync(
        long lecturerId,
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var expired = await context.Assignments
            .Where(a => a.Class.TeacherId == lecturerId
                        && a.Status == OpenStatus
                        && a.DueAt < now)
            .ToListAsync(cancellationToken);

        if (expired.Count == 0)
        {
            return;
        }

        foreach (var item in expired)
        {
            item.Status = ClosedStatus;
            item.UpdatedAt = now;
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<(List<Assignment> Items, int TotalCount)> GetPagedLecturerAssignmentsAsync(
        long lecturerId,
        long? classId,
        string? status,
        DateTime? dueFrom,
        DateTime? dueTo,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Assignments
            .AsNoTracking()
            .Include(a => a.Class)
                .ThenInclude(c => c.Subject)
            .Include(a => a.Template)
            .Include(a => a.AssignmentGroups)
            .Where(a => a.Class.TeacherId == lecturerId);

        if (classId.HasValue)
        {
            query = query.Where(a => a.ClassId == classId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalized = status.Trim().ToUpperInvariant();
            query = query.Where(a => a.Status == normalized);
        }

        if (dueFrom.HasValue)
        {
            query = query.Where(a => a.DueAt >= dueFrom.Value);
        }

        if (dueTo.HasValue)
        {
            query = query.Where(a => a.DueAt <= dueTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmed = keyword.Trim();
            query = query.Where(a =>
                a.Template.Title.Contains(trimmed)
                || a.Class.ClassCode.Contains(trimmed));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(a => a.DueAt)
            .ThenBy(a => a.Class.ClassCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Class?> GetClassWithSubjectAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.Classes
            .AsNoTracking()
            .Include(c => c.Subject)
            .FirstOrDefaultAsync(c => c.ClassId == classId, cancellationToken);
    }

    public Task<List<AssignmentTemplate>> GetAvailableTemplatesForClassAsync(
        long classId,
        long subjectId,
        CancellationToken cancellationToken = default)
    {
        return context.AssignmentTemplates
            .AsNoTracking()
            .Where(t => t.SubjectId == subjectId
                        && !t.Assignments.Any(a => a.ClassId == classId))
            .OrderBy(t => t.Title)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Assignment>> GetReusableGroupAssignmentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.Assignments
            .AsNoTracking()
            .Include(a => a.Template)
            .Include(a => a.AssignmentGroups)
            .Where(a => a.ClassId == classId
                        && a.Template.SubmissionType == GroupSubmissionType
                        && a.AssignmentGroups.Any())
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public Task<List<User>> GetEnrolledActiveStudentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.ClassEnrollments
            .AsNoTracking()
            .Where(ce => ce.ClassId == classId
                         && ce.EnrollmentStatus == EnrolledStatus
                         && ce.Student.AccountStatus == ActiveStatus)
            .Select(ce => ce.Student)
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.UserId)
            .ToListAsync(cancellationToken);
    }

    public Task<Assignment?> GetAssignmentDetailByIdAsync(
        long assignmentId,
        CancellationToken cancellationToken = default)
    {
        return context.Assignments
            .AsNoTracking()
            .AsSplitQuery()
            .Include(a => a.Class)
                .ThenInclude(c => c.Subject)
            .Include(a => a.Template)
            .Include(a => a.AssignmentGroups)
                .ThenInclude(ag => ag.Group)
                    .ThenInclude(g => g.GroupMembers)
                        .ThenInclude(gm => gm.Student)
            .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId, cancellationToken);
    }

    public Task<AssignmentTemplate?> GetTemplateByIdAsync(
        long templateId,
        CancellationToken cancellationToken = default)
    {
        return context.AssignmentTemplates
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.TemplateId == templateId, cancellationToken);
    }

    public Task<bool> ExistsAssignmentForClassTemplateAsync(
        long classId,
        long templateId,
        CancellationToken cancellationToken = default)
    {
        return context.Assignments
            .AsNoTracking()
            .AnyAsync(a => a.ClassId == classId && a.TemplateId == templateId, cancellationToken);
    }

    public Task<Assignment?> GetGroupAssignmentWithGroupsAsync(
        long assignmentId,
        CancellationToken cancellationToken = default)
    {
        return context.Assignments
            .AsNoTracking()
            .Include(a => a.Template)
            .Include(a => a.AssignmentGroups)
                .ThenInclude(ag => ag.Group)
                    .ThenInclude(g => g.GroupMembers)
            .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId, cancellationToken);
    }

    public Task<List<string>> GetExistingGroupNamesInClassAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.Groups
            .AsNoTracking()
            .Where(g => g.ClassId == classId)
            .Select(g => g.GroupName)
            .ToListAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task AddAssignmentAsync(
        Assignment assignment,
        CancellationToken cancellationToken = default)
    {
        await context.Assignments.AddAsync(assignment, cancellationToken);
    }

    public async System.Threading.Tasks.Task AddGroupsAndLinksAsync(
        IEnumerable<Group> newGroups,
        IEnumerable<AssignmentGroup> assignmentGroups,
        CancellationToken cancellationToken = default)
    {
        await context.Groups.AddRangeAsync(newGroups, cancellationToken);
        await context.AssignmentGroups.AddRangeAsync(assignmentGroups, cancellationToken);
    }

    public async System.Threading.Tasks.Task UpdateAssignmentCoreAsync(
        long assignmentId,
        DateTime openAt,
        DateTime dueAt,
        string status,
        CancellationToken cancellationToken = default)
    {
        var tracked = await context.Assignments.FirstOrDefaultAsync(
            a => a.AssignmentId == assignmentId,
            cancellationToken);

        if (tracked is null)
        {
            return;
        }

        tracked.OpenAt = openAt;
        tracked.DueAt = dueAt;
        tracked.Status = status;
        tracked.UpdatedAt = DateTime.UtcNow;

        await context.SaveChangesAsync(cancellationToken);
    }

    public async System.Threading.Tasks.Task ReplaceGroupMembersAsync(
        Dictionary<long, List<long>> groupToStudentIds,
        long teacherId,
        CancellationToken cancellationToken = default)
    {
        var groupIds = groupToStudentIds.Keys.ToList();
        var trackedGroups = await context.Groups
            .Include(g => g.GroupMembers)
            .Where(g => groupIds.Contains(g.GroupId))
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var group in trackedGroups)
        {
            var desiredIds = groupToStudentIds[group.GroupId].ToHashSet();
            var toRemove = group.GroupMembers.Where(gm => !desiredIds.Contains(gm.StudentId)).ToList();
            foreach (var member in toRemove)
            {
                context.GroupMembers.Remove(member);
            }

            var existingIds = group.GroupMembers.Select(gm => gm.StudentId).ToHashSet();
            foreach (var studentId in desiredIds.Where(id => !existingIds.Contains(id)))
            {
                group.GroupMembers.Add(new GroupMember
                {
                    GroupId = group.GroupId,
                    StudentId = studentId,
                    AddedByTeacherId = teacherId,
                    AddedAt = now
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public System.Threading.Tasks.Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
