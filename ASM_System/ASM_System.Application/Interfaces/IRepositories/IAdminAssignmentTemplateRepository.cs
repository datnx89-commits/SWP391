using ASM_System.Domain.Entities;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface IAdminAssignmentTemplateRepository
{
    Task<(List<(AssignmentTemplate Template, int UsageCount)> Items, int TotalCount)> GetPagedAsync(
        long? subjectId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<AssignmentTemplate?> GetByIdAsync(
        long templateId,
        bool trackChanges = false,
        CancellationToken cancellationToken = default);

    Task<int> GetAssignmentUsageCountAsync(long templateId, CancellationToken cancellationToken = default);

    Task<bool> IsUsedByAnyAssignmentAsync(long templateId, CancellationToken cancellationToken = default);

    Task<List<Setting>> GetSubjectOptionsAsync(bool activeOnly = true, CancellationToken cancellationToken = default);

    Task<bool> IsValidSubjectAsync(long subjectId, bool requireActive = true, CancellationToken cancellationToken = default);

    Task<bool> ExistsBySubjectAndTitleAsync(
        long subjectId,
        string title,
        long? excludeTemplateId = null,
        CancellationToken cancellationToken = default);

    Task<AssignmentTemplate> AddAsync(AssignmentTemplate template, CancellationToken cancellationToken = default);

    Task UpdateAsync(AssignmentTemplate template, CancellationToken cancellationToken = default);

    Task DeleteAsync(AssignmentTemplate template, CancellationToken cancellationToken = default);
}
