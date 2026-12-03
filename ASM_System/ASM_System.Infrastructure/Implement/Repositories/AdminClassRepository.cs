using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Infrastructure.Implement.Repositories;

public class AdminClassRepository(AppDbContext context) : IAdminClassRepository
{
    public async Task<(List<(Class ClassEntity, int EnrolledCount)> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        long? subjectId,
        long? semesterId,
        long? lecturerId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Classes
            .AsNoTracking()
            .Include(c => c.Subject)
            .Include(c => c.Semester)
            .Include(c => c.Teacher)
            .AsQueryable();

        if (subjectId.HasValue && subjectId.Value > 0)
        {
            query = query.Where(c => c.SubjectId == subjectId.Value);
        }

        if (semesterId.HasValue && semesterId.Value > 0)
        {
            query = query.Where(c => c.SemesterId == semesterId.Value);
        }

        if (lecturerId.HasValue && lecturerId.Value > 0)
        {
            query = query.Where(c => c.TeacherId == lecturerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(c => c.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(c =>
                c.ClassCode.Contains(term) ||
                c.Subject.SettingKey.Contains(term) ||
                c.Subject.SettingValue.Contains(term) ||
                c.Semester.SettingValue.Contains(term) ||
                c.Teacher.FullName.Contains(term) ||
                c.Teacher.Email.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(c => c.ClassId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                ClassEntity = c,
                EnrolledCount = c.ClassEnrollments.Count(ce => ce.EnrollmentStatus == "ENROLLED")
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => (r.ClassEntity, r.EnrolledCount)).ToList();
        return (items, totalCount);
    }

    public async Task<Class?> GetByIdAsync(
        long classId,
        bool trackChanges = false,
        CancellationToken cancellationToken = default)
    {
        var query = context.Classes
            .Include(c => c.Subject)
            .Include(c => c.Semester)
            .Include(c => c.Teacher)
            .AsQueryable();

        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(c => c.ClassId == classId, cancellationToken);
    }

    public async Task<(int EnrolledCount, int AssignmentCount, int GroupCount)> GetCountsAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        var enrolledCount = await context.ClassEnrollments
            .AsNoTracking()
            .CountAsync(ce => ce.ClassId == classId && ce.EnrollmentStatus == "ENROLLED", cancellationToken);

        var assignmentCount = await context.Assignments
            .AsNoTracking()
            .CountAsync(a => a.ClassId == classId, cancellationToken);

        var groupCount = await context.Groups
            .AsNoTracking()
            .CountAsync(g => g.ClassId == classId, cancellationToken);

        return (enrolledCount, assignmentCount, groupCount);
    }

    public async Task<List<Setting>> GetSubjectsAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var query = context.Settings
            .AsNoTracking()
            .Where(s => s.SettingKey.StartsWith("SUBJECT_"));

        if (activeOnly)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query.OrderBy(s => s.SettingValue).ToListAsync(cancellationToken);
    }

    public async Task<List<Setting>> GetSemestersAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var query = context.Settings
            .AsNoTracking()
            .Where(s => s.SettingKey.StartsWith("SEMESTER_"));

        if (activeOnly)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query.OrderByDescending(s => s.SettingId).ToListAsync(cancellationToken);
    }

    public async Task<List<User>> GetLecturersAsync(bool activeOnly = true, CancellationToken cancellationToken = default)
    {
        var query = context.Users
            .AsNoTracking()
            .Where(u => u.UserRoles.Any(ur => ur.Role.SettingKey == "ROLE_LECTURER"));

        if (activeOnly)
        {
            query = query.Where(u => u.AccountStatus == "ACTIVE");
        }

        return await query.OrderBy(u => u.FullName).ToListAsync(cancellationToken);
    }

    public async Task<bool> IsValidSubjectAsync(
        long subjectId,
        bool requireActive = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Settings
            .AsNoTracking()
            .Where(s => s.SettingId == subjectId && s.SettingKey.StartsWith("SUBJECT_"));

        if (requireActive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> IsValidSemesterAsync(
        long semesterId,
        bool requireActive = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Settings
            .AsNoTracking()
            .Where(s => s.SettingId == semesterId && s.SettingKey.StartsWith("SEMESTER_"));

        if (requireActive)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> IsValidLecturerAsync(
        long teacherId,
        bool requireActive = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Users
            .AsNoTracking()
            .Where(u => u.UserId == teacherId &&
                        u.UserRoles.Any(ur => ur.Role.SettingKey == "ROLE_LECTURER"));

        if (requireActive)
        {
            query = query.Where(u => u.AccountStatus == "ACTIVE");
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<bool> ExistsByClassCodeAsync(
        string classCode,
        long? excludeClassId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = classCode.Trim().ToUpperInvariant();
        var query = context.Classes
            .AsNoTracking()
            .Where(c => c.ClassCode == normalizedCode);

        if (excludeClassId.HasValue)
        {
            query = query.Where(c => c.ClassId != excludeClassId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<HashSet<string>> GetExistingClassCodesAsync(CancellationToken cancellationToken = default)
    {
        var codes = await context.Classes
            .AsNoTracking()
            .Select(c => c.ClassCode)
            .ToListAsync(cancellationToken);

        return new HashSet<string>(codes, StringComparer.OrdinalIgnoreCase);
    }

    public async Task<Class> AddAsync(Class classEntity, CancellationToken cancellationToken = default)
    {
        context.Classes.Add(classEntity);
        await context.SaveChangesAsync(cancellationToken);
        return classEntity;
    }

    public async Task UpdateAsync(Class classEntity, CancellationToken cancellationToken = default)
    {
        context.Classes.Update(classEntity);
        await context.SaveChangesAsync(cancellationToken);
    }
}
