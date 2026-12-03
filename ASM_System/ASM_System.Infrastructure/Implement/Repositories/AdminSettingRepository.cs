using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Infrastructure.Implement.Repositories;

public class AdminSettingRepository(AppDbContext context) : IAdminSettingRepository
{
    public async Task<(List<Setting> Items, int TotalCount)> GetPagedAsync(
        string? typePrefix,
        bool? isActive,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.Settings
            .AsNoTracking()
            .Where(s =>
                s.SettingKey.StartsWith("ROLE_") ||
                s.SettingKey.StartsWith("SUBJECT_") ||
                s.SettingKey.StartsWith("SEMESTER_"));

        if (!string.IsNullOrWhiteSpace(typePrefix))
        {
            query = query.Where(s => s.SettingKey.StartsWith(typePrefix));
        }

        if (isActive.HasValue)
        {
            query = query.Where(s => s.IsActive == isActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(s =>
                s.SettingKey.Contains(term) ||
                s.SettingValue.Contains(term) ||
                s.Description.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(s =>
                s.SettingKey.StartsWith("ROLE_") ? 1 :
                s.SettingKey.StartsWith("SEMESTER_") ? 2 : 3)
            .ThenByDescending(s => s.SettingId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<Setting?> GetByIdAsync(
        long settingId,
        bool trackChanges = false,
        CancellationToken cancellationToken = default)
    {
        var query = trackChanges
            ? context.Settings.AsQueryable()
            : context.Settings.AsNoTracking();

        return await query.FirstOrDefaultAsync(s => s.SettingId == settingId, cancellationToken);
    }

    public async Task<bool> ExistsByKeyAsync(
        string settingKey,
        long? excludeSettingId = null,
        CancellationToken cancellationToken = default)
    {
        var query = context.Settings
            .AsNoTracking()
            .Where(s => s.SettingKey == settingKey);

        if (excludeSettingId.HasValue)
        {
            query = query.Where(s => s.SettingId != excludeSettingId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<Setting> AddAsync(Setting setting, CancellationToken cancellationToken = default)
    {
        context.Settings.Add(setting);
        await context.SaveChangesAsync(cancellationToken);
        return setting;
    }

    public async Task UpdateAsync(Setting setting, CancellationToken cancellationToken = default)
    {
        context.Settings.Update(setting);
        await context.SaveChangesAsync(cancellationToken);
    }
}
