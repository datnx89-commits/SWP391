using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IAdminUserService
{
    Task<UserPage> SearchAsync(string? query, string? status, int page);
    Task<AdminStats> GetStatsAsync();
    Task<UserInfo?> GetAsync(long userId);
    Task<Result> CreateAsync(RegisterRequest request, string role);
    Task<Result> UpdateAsync(long userId, AdminUserUpdate update, long actorId);
    Task<Result> ChangeStatusAsync(long userId, bool active, long actorId);
    Task<Result> ResetPasswordAsync(long userId, string newPassword);
}
