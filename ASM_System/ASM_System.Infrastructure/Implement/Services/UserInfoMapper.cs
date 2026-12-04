using ASM_System.Application.DTOs.Accounts;
using ASM_System.Domain.Entities;

namespace ASM_System.Infrastructure.Implement.Services;

internal static class UserInfoMapper
{
    public static UserInfo ToInfo(User user) => new(user.UserId, user.Username, user.Email,
        user.FullName, user.AccountStatus, user.Phone, user.Address, user.Bio, user.AvatarUrl,
        user.UserRoles.Select(x => x.Role.SettingKey).ToArray());
}
