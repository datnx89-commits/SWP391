using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class ProfileService(IUserRepository users, IPasswordService passwords,
    IAvatarStorage avatars) : IProfileService
{
    public async Task<UserInfo?> GetProfileAsync(long userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : UserInfoMapper.ToInfo(user);
    }

    public async Task<Result> UpdateProfileAsync(long userId, ProfileUpdate update,
        Stream? avatarContent = null, CancellationToken cancellationToken = default)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return Result.Fail("Không tìm thấy tài khoản.");
        if (avatarContent is not null)
        {
            var upload = await avatars.SaveAsync(avatarContent, cancellationToken);
            if (!upload.Success) return Result.Fail(upload.Error!);
            user.AvatarUrl = upload.Value;
        }
        user.FullName = update.FullName.Trim();
        user.Phone = update.Phone?.Trim();
        user.Address = update.Address?.Trim();
        user.Bio = update.Bio?.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }

    public async Task<Result> ChangePasswordAsync(long userId, string currentPassword, string newPassword)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null || !passwords.Verify(user, currentPassword))
            return Result.Fail("Mật khẩu hiện tại không đúng.");
        if (!PasswordRules.IsValid(newPassword))
            return Result.Fail("Mật khẩu mới phải có ít nhất 12 ký tự.");
        user.PasswordHash = passwords.Hash(user, newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }
}
