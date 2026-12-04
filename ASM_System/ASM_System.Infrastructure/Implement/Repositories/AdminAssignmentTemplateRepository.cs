using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Infrastructure.Implement.Repositories;

public class AdminAssignmentTemplateRepository(AppDbContext context) : IAdminAssignmentTemplateRepository
{
    public async Task<(List<(AssignmentTemplate Template, int UsageCount)> Items, int TotalCount)> GetPagedAsync(
        long? subjectId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = context.AssignmentTemplates
            .AsNoTracking()
            .Include(t => t.Subject)
            .Include(t => t.CreatedBySubjectManager)
            .AsQueryable();

        if (subjectId.HasValue && subjectId.Value > 0)
        {
            query = query.Where(t => t.SubjectId == subjectId.Value);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim();
            query = query.Where(t =>
                t.Title.Contains(term) ||
                t.Description.Contains(term) ||
                t.Subject.SettingKey.Contains(term) ||
                t.Subject.SettingValue.Contains(term));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderByDescending(t => t.TemplateId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new
            {
                Template = t,
                UsageCount = t.Assignments.Count
            })
            .ToListAsync(cancellationToken);

        var items = rows.Select(r => (r.Template, r.UsageCount)).ToList();
        return (items, totalCount);
    }

    public async Task<AssignmentTemplate?> GetByIdAsync(
        long templateId,
        bool trackChanges = false,
        CancellationToken cancellationToken = default)
    {
        var query = context.AssignmentTemplates
            .Include(t => t.Subject)
            .Include(t => t.CreatedBySubjectManager)
            .AsQueryable();

        if (!trackChanges)
        {
            query = query.AsNoTracking();
        }

        return await query.FirstOrDefaultAsync(t => t.TemplateId == templateId, cancellationToken);
    }

    public async Task<int> GetAssignmentUsageCountAsync(long templateId, CancellationToken cancellationToken = default)
    {
        return await context.Assignments
            .AsNoTracking()
            .CountAsync(a => a.TemplateId == templateId, cancellationToken);
    }

    public async Task<bool> IsUsedByAnyAssignmentAsync(long templateId, CancellationToken cancellationToken = default)
    {
        return await context.Assignments
            .AsNoTracking()
            .AnyAsync(a => a.TemplateId == templateId, cancellationToken);
    }

    public async Task<List<Setting>> GetSubjectOptionsAsync(
        bool activeOnly = true,
        CancellationToken cancellationToken = default)
    {
        var query = context.Settings
            .AsNoTracking()
            .Where(s => s.SettingKey.StartsWith("SUBJECT_"));

        if (activeOnly)
        {
            query = query.Where(s => s.IsActive);
        }

        return await query
            .OrderBy(s => s.SettingValue)
            .ToListAsync(cancellationToken);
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

    public async Task<bool> ExistsBySubjectAndTitleAsync(
        long subjectId,
        string title,
        long? excludeTemplateId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedTitle = title.Trim();
        var query = context.AssignmentTemplates
            .AsNoTracking()
            .Where(t => t.SubjectId == subjectId && t.Title == normalizedTitle);

        if (excludeTemplateId.HasValue)
        {
            query = query.Where(t => t.TemplateId != excludeTemplateId.Value);
        }

        return await query.AnyAsync(cancellationToken);
    }

    public async Task<AssignmentTemplate> AddAsync(
        AssignmentTemplate template,
        CancellationToken cancellationToken = default)
    {
        context.AssignmentTemplates.Add(template);
        await context.SaveChangesAsync(cancellationToken);
        return template;
    }

    public async Task UpdateAsync(
        AssignmentTemplate template,
        CancellationToken cancellationToken = default)
    {
        context.AssignmentTemplates.Update(template);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(
        AssignmentTemplate template,
        CancellationToken cancellationToken = default)
    {
        context.AssignmentTemplates.Remove(template);
        await context.SaveChangesAsync(cancellationToken);
    }
}
