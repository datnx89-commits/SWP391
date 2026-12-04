using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Repositories;

public class LecturerClassRepository(AppDbContext context) : ILecturerClassRepository
{
    private const string SemesterPrefix = "SEMESTER_";
    private const string ActiveStatus = "ACTIVE";

    public Task<string?> GetLecturerFullNameAsync(
        long lecturerId,
        CancellationToken cancellationToken = default)
    {
        return context.Users
            .AsNoTracking()
            .Where(u => u.UserId == lecturerId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<List<Setting>> GetActiveSemestersAsync(CancellationToken cancellationToken = default)
    {
        return context.Settings
            .AsNoTracking()
            .Where(s => s.IsActive && s.SettingKey.StartsWith(SemesterPrefix))
            .OrderBy(s => s.SettingValue)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsValidSemesterAsync(
        long semesterId,
        CancellationToken cancellationToken = default)
    {
        return context.Settings
            .AsNoTracking()
            .AnyAsync(
                s => s.SettingId == semesterId
                     && s.IsActive
                     && s.SettingKey.StartsWith(SemesterPrefix),
                cancellationToken);
    }

    public Task<List<Class>> GetLecturerClassesWithEnrollmentsAsync(
        long lecturerId,
        long? semesterId,
        CancellationToken cancellationToken = default)
    {
        var query = BuildBaseLecturerClassesQuery(lecturerId, semesterId);

        return query
            .OrderBy(c => c.Status == ActiveStatus ? 0 : 1)
            .ThenBy(c => c.ClassCode)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<Class> Items, int TotalCount)> GetPagedLecturerClassesAsync(
        long lecturerId,
        string? keyword,
        long? semesterId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = BuildFilteredClassesQuery(lecturerId, keyword, semesterId, status);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(c => c.Status == ActiveStatus ? 0 : 1)
            .ThenBy(c => c.ClassCode)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public Task<Class?> GetClassDetailByIdAsync(
        long classId,
        CancellationToken cancellationToken = default)
    {
        return context.Classes
            .AsNoTracking()
            .AsSplitQuery()
            .Include(c => c.Subject)
            .Include(c => c.Semester)
            .Include(c => c.Teacher)
            .Include(c => c.ClassEnrollments)
                .ThenInclude(ce => ce.Student)
            .Include(c => c.Assignments)
            .Include(c => c.Groups)
            .FirstOrDefaultAsync(c => c.ClassId == classId, cancellationToken);
    }

    private IQueryable<Class> BuildBaseLecturerClassesQuery(long lecturerId, long? semesterId)
    {
        var query = context.Classes
            .AsNoTracking()
            .Include(c => c.Subject)
            .Include(c => c.Semester)
            .Include(c => c.ClassEnrollments)
            .Where(c => c.TeacherId == lecturerId);

        if (semesterId.HasValue)
        {
            query = query.Where(c => c.SemesterId == semesterId.Value);
        }

        return query;
    }

    private IQueryable<Class> BuildFilteredClassesQuery(
        long lecturerId,
        string? keyword,
        long? semesterId,
        string? status)
    {
        var query = BuildBaseLecturerClassesQuery(lecturerId, semesterId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim().ToUpperInvariant();
            query = query.Where(c => c.Status == normalizedStatus);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var trimmedKeyword = keyword.Trim();
            query = query.Where(c =>
                c.ClassCode.Contains(trimmedKeyword)
                || c.Subject.SettingValue.Contains(trimmedKeyword)
                || c.Subject.SettingKey.Contains(trimmedKeyword));
        }

        return query;
    }
}
