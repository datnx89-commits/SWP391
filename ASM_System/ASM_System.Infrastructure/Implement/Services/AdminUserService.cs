using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class AdminUserService(IUserRepository users, IPasswordService passwords) : IAdminUserService
{
    public async Task<UserPage> SearchAsync(string? query, string? status, int page)
    {
        page = Math.Clamp(page, 1, 1_000_000);
        const int pageSize = 20;
        var (items, total) = await users.SearchAsync(query?.Trim(), status, page, pageSize);
        return new UserPage(items.Select(UserInfoMapper.ToInfo).ToArray(), page, pageSize, total);
    }

    public Task<AdminStats> GetStatsAsync() => users.GetStatsAsync();

    public async Task<UserInfo?> GetAsync(long userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : UserInfoMapper.ToInfo(user);
    }

    public async Task<Result> CreateAsync(RegisterRequest request, string roleKey)
    {
        if (!PasswordRules.IsValid(request.Password)) return Result.Fail("Mật khẩu phải có ít nhất 12 ký tự.");
        if (await users.FindByUsernameAsync(request.Username.Trim()) is not null ||
            await users.FindByEmailAsync(request.Email.Trim()) is not null)
            return Result.Fail("Tên đăng nhập hoặc email đã được sử dụng.");
        var role = await users.FindRoleAsync(roleKey);
        if (role is null) return Result.Fail("Vai trò không hợp lệ.");
        var now = DateTime.UtcNow;
        var user = new User
        {
            Username = request.Username.Trim(), Email = request.Email.Trim(), FullName = request.FullName.Trim(),
            AccountStatus = "ACTIVE", EmailVerifiedAt = now, CreatedAt = now, UpdatedAt = now
        };
        user.PasswordHash = passwords.Hash(user, request.Password);
        user.UserRoles.Add(new UserRole { RoleId = role.SettingId, AssignedAt = now });
        await users.AddAsync(user);
        await users.SaveAsync();
        return Result.Ok();
    }

    public async Task<Result> UpdateAsync(long userId, AdminUserUpdate update, long actorId)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return Result.Fail("Không tìm thấy tài khoản.");
        if (userId == actorId && user.UserRoles.Any(x => x.Role.SettingKey == "ROLE_ADMINISTRATOR") &&
            update.Role != "ROLE_ADMINISTRATOR")
            return Result.Fail("Bạn không thể tự bỏ quyền quản trị của mình.");
        var role = await users.FindRoleAsync(update.Role);
        if (role is null) return Result.Fail("Vai trò không hợp lệ.");
        var email = update.Email.Trim();
        var existing = await users.FindByEmailAsync(email);
        if (existing is not null && existing.UserId != userId) return Result.Fail("Email đã được sử dụng.");
        user.Email = email;
        user.FullName = update.FullName.Trim();
        foreach (var current in user.UserRoles.Where(x => x.RoleId != role.SettingId).ToArray())
            user.UserRoles.Remove(current);
        if (!user.UserRoles.Any(x => x.RoleId == role.SettingId))
            user.UserRoles.Add(new UserRole { UserId = userId, RoleId = role.SettingId, AssignedAt = DateTime.UtcNow });
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }

    public async Task<Result> ChangeStatusAsync(long userId, bool active, long actorId)
    {
        if (userId == actorId && !active) return Result.Fail("Bạn không thể tự vô hiệu hóa tài khoản của mình.");
        var user = await users.FindByIdAsync(userId);
        if (user is null) return Result.Fail("Không tìm thấy tài khoản.");
        user.AccountStatus = active ? "ACTIVE" : "INACTIVE";
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }

    public async Task<Result> ResetPasswordAsync(long userId, string newPassword)
    {
        if (!PasswordRules.IsValid(newPassword)) return Result.Fail("Mật khẩu phải có ít nhất 12 ký tự.");
        var user = await users.FindByIdAsync(userId);
        if (user is null) return Result.Fail("Không tìm thấy tài khoản.");
        user.PasswordHash = passwords.Hash(user, newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }
}
