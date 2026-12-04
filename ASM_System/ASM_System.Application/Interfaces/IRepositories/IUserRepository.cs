using ASM_System.Domain.Entities;
using ASM_System.Application.DTOs.Accounts;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface IUserRepository
{
    Task<User?> FindByIdAsync(long id);
    Task<User?> FindByIdentifierAsync(string identifier);
    Task<User?> FindByUsernameAsync(string username);
    Task<User?> FindByEmailAsync(string email);
    Task<User?> FindByTokenHashAsync(string hash);
    Task<Setting?> FindRoleAsync(string roleKey);
    Task<(IReadOnlyList<User> Users, int Total)> SearchAsync(string? query, string? status, int page, int pageSize);
    Task<AdminStats> GetStatsAsync();
    Task AddAsync(User user);
    Task SaveAsync();
}
