using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IProfileService
{
    Task<UserInfo?> GetProfileAsync(long userId);
    Task<Result> UpdateProfileAsync(long userId, ProfileUpdate update,
        Stream? avatarContent = null, CancellationToken cancellationToken = default);
    Task<Result> ChangePasswordAsync(long userId, string currentPassword, string newPassword);
}
