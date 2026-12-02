using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Repositories;

public class LecturerGroupRepository(AppDbContext context) : ILecturerGroupRepository
{
    private const string ActiveStatus = "ACTIVE";
    private const string DroppedStatus = "DROPPED";
    private const string GroupSubmissionType = "GROUP";

    public Task<Class?> GetClassByIdAsync(long classId, CancellationToken cancellationToken = default)
    {
        return context.Classes
            .AsNoTracking()
            .Include(c => c.Subject)
            .FirstOrDefaultAsync(c => c.ClassId == classId, cancellationToken);
    }

    public async Task<(List<Group> Items, int TotalCount)> GetPagedLecturerGroupsAsync(
        long lecturerId,
        long? classId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Groups
            .AsNoTracking()
            .AsSplitQuery()
            .Include(g => g.Class)
                .ThenInclude(c => c.Subject)
            .Include(g => g.CreatedByTeacher)
            .Include(g => g.GroupMembers)
            .Include(g => g.AssignmentGroups)
                .ThenInclude(ag => ag.Assignment)
                    .ThenInclude(a => a.Template)
            .Include(g => g.AssignmentGroups)
                .ThenInclude(ag => ag.Tasks)
            .Where(g => g.Class.TeacherId == lecturerId);

        if (classId.HasValue)
        {
            query = query.Where(g => g.ClassId == classId.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmed = keyword.Trim();
            query = query.Where(g => g.GroupName.Contains(trimmed));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(g => g.Class.ClassCode)
            .ThenBy(g => g.GroupName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Group?> GetGroupDetailByIdAsync(long groupId, CancellationToken cancellationToken = default)
    {
        return context.Groups
            .AsNoTracking()
            .AsSplitQuery()
            .Include(g => g.Class)
                .ThenInclude(c => c.Subject)
            .Include(g => g.CreatedByTeacher)
            .Include(g => g.GroupMembers)
                .ThenInclude(gm => gm.Student)
            .Include(g => g.AssignmentGroups)
                .ThenInclude(ag => ag.Assignment)
                    .ThenInclude(a => a.Template)
            .Include(g => g.AssignmentGroups)
                .ThenInclude(ag => ag.Tasks)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, cancellationToken);
    }

    public Task<List<User>> GetEnrolledNonDroppedStudentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.ClassEnrollments
            .AsNoTracking()
            .Where(ce => ce.ClassId == classId
                         && ce.EnrollmentStatus != DroppedStatus
                         && ce.Student.AccountStatus == ActiveStatus)
            .Select(ce => ce.Student)
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.UserId)
            .ToListAsync(cancellationToken);
    }

    public Task<List<Assignment>> GetGroupAssignmentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.Assignments
            .AsNoTracking()
            .Include(a => a.Template)
            .Include(a => a.AssignmentGroups)
            .Where(a => a.ClassId == classId && a.Template.SubmissionType == GroupSubmissionType)
            .OrderByDescending(a => a.DueAt)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> ExistsGroupNameInClassAsync(
        long classId,
        string groupName,
        long? excludeGroupId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.Groups
            .AsNoTracking()
            .Where(g => g.ClassId == classId && g.GroupName == groupName);

        if (excludeGroupId.HasValue)
        {
            query = query.Where(g => g.GroupId != excludeGroupId.Value);
        }

        return query.AnyAsync(cancellationToken);
    }

    public Task<Assignment?> GetAssignmentByIdAsync(long assignmentId, CancellationToken cancellationToken = default)
    {
        return context.Assignments
            .AsNoTracking()
            .Include(a => a.Template)
            .FirstOrDefaultAsync(a => a.AssignmentId == assignmentId, cancellationToken);
    }

    public async Task<long> CreateGroupAsync(
        Group group,
        IEnumerable<GroupMember> members,
        AssignmentGroup? assignmentLink,
        CancellationToken cancellationToken = default)
    {
        foreach (var member in members)
        {
            group.GroupMembers.Add(member);
        }

        if (assignmentLink is not null)
        {
            group.AssignmentGroups.Add(assignmentLink);
        }

        await context.Groups.AddAsync(group, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return group.GroupId;
    }

    public async System.Threading.Tasks.Task UpdateGroupAsync(
        long groupId,
        string groupName,
        long? assignmentId,
        List<long>? newStudentIds,
        long teacherId,
        CancellationToken cancellationToken = default)
    {
        var tracked = await context.Groups
            .Include(g => g.GroupMembers)
            .Include(g => g.AssignmentGroups)
            .FirstOrDefaultAsync(g => g.GroupId == groupId, cancellationToken);

        if (tracked is null)
        {
            return;
        }

        tracked.GroupName = groupName;

        if (assignmentId.HasValue
            && !tracked.AssignmentGroups.Any(ag => ag.AssignmentId == assignmentId.Value))
        {
            tracked.AssignmentGroups.Add(new AssignmentGroup
            {
                AssignmentId = assignmentId.Value,
                GroupId = tracked.GroupId
            });
        }

        if (newStudentIds is not null)
        {
            var desiredSet = newStudentIds.ToHashSet();
            var toRemove = tracked.GroupMembers.Where(gm => !desiredSet.Contains(gm.StudentId)).ToList();
            foreach (var member in toRemove)
            {
                context.GroupMembers.Remove(member);
            }

            var existingSet = tracked.GroupMembers.Select(gm => gm.StudentId).ToHashSet();
            var now = DateTime.UtcNow;
            foreach (var studentId in desiredSet.Where(id => !existingSet.Contains(id)))
            {
                tracked.GroupMembers.Add(new GroupMember
                {
                    GroupId = tracked.GroupId,
                    StudentId = studentId,
                    AddedByTeacherId = teacherId,
                    AddedAt = now
                });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
