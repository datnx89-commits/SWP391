using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Infrastructure.Implement.Repositories;

public sealed class UserRepository(AppDbContext db) : IUserRepository
{
    private IQueryable<User> WithRoles() => db.Users.Include(u => u.UserRoles).ThenInclude(ur => ur.Role);

    public Task<User?> FindByIdAsync(long id) => WithRoles().SingleOrDefaultAsync(u => u.UserId == id);
    public async Task<User?> FindByIdentifierAsync(string identifier) =>
        await WithRoles().SingleOrDefaultAsync(u => u.Username == identifier) ??
        await WithRoles().SingleOrDefaultAsync(u => u.Email == identifier);
    public Task<User?> FindByUsernameAsync(string username) => WithRoles().SingleOrDefaultAsync(u => u.Username == username);
    public Task<User?> FindByEmailAsync(string email) => WithRoles().SingleOrDefaultAsync(u => u.Email == email);
    public Task<User?> FindByTokenHashAsync(string hash) => WithRoles().SingleOrDefaultAsync(u => u.Token == hash);
    public Task<Setting?> FindRoleAsync(string roleKey) => db.Settings.SingleOrDefaultAsync(s => s.SettingKey == roleKey && s.IsActive);

    public async Task<(IReadOnlyList<User> Users, int Total)> SearchAsync(string? query, string? status, int page, int pageSize)
    {
        var filtered = WithRoles().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query))
            filtered = filtered.Where(u => u.Username.Contains(query) || u.Email.Contains(query) || u.FullName.Contains(query));
        if (status is "ACTIVE" or "INACTIVE" or "PENDING_VERIFICATION" or "LOCKED")
            filtered = filtered.Where(u => u.AccountStatus == status);
        var total = await filtered.CountAsync();
        var items = await filtered.OrderBy(u => u.UserId).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return (items, total);
    }

    public async Task<AdminStats> GetStatsAsync()
    {
        var counts = await db.Users.GroupBy(_ => 1).Select(g => new
        {
            Total = g.Count(), Active = g.Count(u => u.AccountStatus == "ACTIVE"),
            Pending = g.Count(u => u.AccountStatus == "PENDING_VERIFICATION")
        }).SingleOrDefaultAsync();
        return new AdminStats(counts?.Total ?? 0, counts?.Active ?? 0, counts?.Pending ?? 0,
            await db.Classes.CountAsync(), await db.Assignments.CountAsync(), await db.Groups.CountAsync());
    }

    public Task AddAsync(User user) => db.Users.AddAsync(user).AsTask();
    public Task SaveAsync() => db.SaveChangesAsync();
}
