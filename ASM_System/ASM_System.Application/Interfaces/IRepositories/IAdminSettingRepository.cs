using ASM_System.Domain.Entities;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface IAdminSettingRepository
{
    Task<(List<Setting> Items, int TotalCount)> GetPagedAsync(
        string? typePrefix,
        bool? isActive,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Setting?> GetByIdAsync(long settingId, bool trackChanges = false, CancellationToken cancellationToken = default);

    Task<bool> ExistsByKeyAsync(string settingKey, long? excludeSettingId = null, CancellationToken cancellationToken = default);

    Task<Setting> AddAsync(Setting setting, CancellationToken cancellationToken = default);

    Task UpdateAsync(Setting setting, CancellationToken cancellationToken = default);
}
