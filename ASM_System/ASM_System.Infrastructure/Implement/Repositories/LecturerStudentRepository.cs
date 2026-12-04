using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Repositories;

public class LecturerStudentRepository(AppDbContext context) : ILecturerStudentRepository
{
    private const string StudentRoleKey = "ROLE_STUDENT";
    private const string ActiveStatus = "ACTIVE";
    private const string EnrolledStatus = "ENROLLED";

    public Task<Class?> GetClassWithEnrollmentsAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.Classes
            .AsNoTracking()
            .Include(c => c.ClassEnrollments)
            .FirstOrDefaultAsync(c => c.ClassId == classId, cancellationToken);
    }

    public async Task<(List<ClassEnrollment> Items, int TotalCount)> GetPagedLecturerStudentsAsync(
        long lecturerId,
        long? classId,
        string? keyword,
        string? enrollmentStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.ClassEnrollments
            .AsNoTracking()
            .Include(ce => ce.Class)
                .ThenInclude(c => c.Subject)
            .Include(ce => ce.Student)
            .Where(ce => ce.Class.TeacherId == lecturerId);

        if (classId.HasValue)
        {
            query = query.Where(ce => ce.ClassId == classId.Value);
        }

        if (!string.IsNullOrWhiteSpace(enrollmentStatus))
        {
            var normalizedStatus = enrollmentStatus.Trim().ToUpperInvariant();
            query = query.Where(ce => ce.EnrollmentStatus == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmed = keyword.Trim();
            query = query.Where(ce =>
                ce.Student.FullName.Contains(trimmed)
                || ce.Student.Username.Contains(trimmed)
                || ce.Student.Email.Contains(trimmed));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(ce => ce.Class.ClassCode)
            .ThenBy(ce => ce.Student.FullName)
            .ThenBy(ce => ce.StudentId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<List<User>> GetAvailableStudentsForClassAsync(
        long classId,
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        var query = BuildActiveStudentsQuery()
            .Where(u => !u.ClassEnrollments.Any(ce => ce.ClassId == classId));

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmed = keyword.Trim();
            query = query.Where(u =>
                u.FullName.Contains(trimmed)
                || u.Username.Contains(trimmed)
                || u.Email.Contains(trimmed));
        }

        return query
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.UserId)
            .ToListAsync(cancellationToken);
    }

    public Task<List<User>> GetActiveStudentsByIdsAsync(
        IEnumerable<long> studentIds,
        CancellationToken cancellationToken = default)
    {
        var ids = studentIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return System.Threading.Tasks.Task.FromResult(new List<User>());
        }

        return BuildActiveStudentsQuery()
            .Where(u => ids.Contains(u.UserId))
            .ToListAsync(cancellationToken);
    }

    public async Task<HashSet<long>> GetEnrolledStudentIdsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        var ids = await context.ClassEnrollments
            .AsNoTracking()
            .Where(ce => ce.ClassId == classId)
            .Select(ce => ce.StudentId)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }

    public Task<List<Class>> GetClassesByLecturerAsync(
        long lecturerId,
        CancellationToken cancellationToken = default)
    {
        return context.Classes
            .AsNoTracking()
            .Include(c => c.ClassEnrollments)
            .Where(c => c.TeacherId == lecturerId)
            .ToListAsync(cancellationToken);
    }

    public Task<List<User>> GetAllActiveStudentsAsync(CancellationToken cancellationToken = default)
    {
        return BuildActiveStudentsQuery().ToListAsync(cancellationToken);
    }

    public async Task<Dictionary<long, HashSet<long>>> GetEnrolledStudentIdsByClassIdsAsync(
        IEnumerable<long> classIds,
        CancellationToken cancellationToken = default)
    {
        var ids = classIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new Dictionary<long, HashSet<long>>();
        }

        var rows = await context.ClassEnrollments
            .AsNoTracking()
            .Where(ce => ids.Contains(ce.ClassId))
            .Select(ce => new { ce.ClassId, ce.StudentId })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(r => r.ClassId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.StudentId).ToHashSet());
    }

    public Task<ClassEnrollment?> GetClassEnrollmentDetailAsync(
        long classId,
        long studentId,
        CancellationToken cancellationToken = default)
    {
        return context.ClassEnrollments
            .AsNoTracking()
            .Include(ce => ce.Class)
                .ThenInclude(c => c.Subject)
            .Include(ce => ce.Class)
                .ThenInclude(c => c.Semester)
            .Include(ce => ce.Student)
            .FirstOrDefaultAsync(
                ce => ce.ClassId == classId && ce.StudentId == studentId,
                cancellationToken);
    }

    public Task<bool> IsStudentEnrolledInClassAsync(
        long classId,
        long studentId,
        CancellationToken cancellationToken = default)
    {
        return context.ClassEnrollments
            .AsNoTracking()
            .AnyAsync(ce => ce.ClassId == classId && ce.StudentId == studentId, cancellationToken);
    }

    public Task<int> CountEnrolledStudentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.ClassEnrollments
            .AsNoTracking()
            .CountAsync(
                ce => ce.ClassId == classId && ce.EnrollmentStatus == EnrolledStatus,
                cancellationToken);
    }

    public async System.Threading.Tasks.Task AddClassEnrollmentsAsync(
        IEnumerable<ClassEnrollment> enrollments,
        CancellationToken cancellationToken = default)
    {
        await context.ClassEnrollments.AddRangeAsync(enrollments, cancellationToken);
    }

    public async System.Threading.Tasks.Task UpdateEnrollmentAsync(
        ClassEnrollment currentEnrollment,
        long targetClassId,
        string enrollmentStatus,
        CancellationToken cancellationToken = default)
    {
        var tracked = await context.ClassEnrollments.FirstOrDefaultAsync(
            ce => ce.ClassId == currentEnrollment.ClassId && ce.StudentId == currentEnrollment.StudentId,
            cancellationToken);

        if (tracked is null)
        {
            return;
        }

        if (targetClassId == currentEnrollment.ClassId)
        {
            tracked.EnrollmentStatus = enrollmentStatus;
        }
        else
        {
            context.ClassEnrollments.Remove(tracked);
            await context.ClassEnrollments.AddAsync(
                new ClassEnrollment
                {
                    ClassId = targetClassId,
                    StudentId = currentEnrollment.StudentId,
                    EnrollmentStatus = enrollmentStatus,
                    EnrolledAt = currentEnrollment.EnrolledAt
                },
                cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    public System.Threading.Tasks.Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<User> BuildActiveStudentsQuery()
    {
        return context.Users
            .AsNoTracking()
            .Where(u => u.AccountStatus == ActiveStatus
                        && u.UserRoles.Any(ur => ur.Role.IsActive && ur.Role.SettingKey == StudentRoleKey));
    }
}
