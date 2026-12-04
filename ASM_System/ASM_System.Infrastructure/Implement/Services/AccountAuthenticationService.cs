using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class AccountAuthenticationService(IUserRepository users, IPasswordService passwords)
    : IAccountAuthenticationService
{
    public async Task<Result<LoginInfo>> LoginAsync(string identifier, string password)
    {
        var user = await users.FindByIdentifierAsync(identifier.Trim());
        if (user is null || !passwords.Verify(user, password))
            return Result<LoginInfo>.Fail("Tên đăng nhập/email hoặc mật khẩu không đúng.");
        if (user.AccountStatus != "ACTIVE")
            return Result<LoginInfo>.Fail("Tài khoản chưa được xác thực hoặc đã bị vô hiệu hóa.");

        user.LastLoginAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result<LoginInfo>.Ok(new LoginInfo(
            UserInfoMapper.ToInfo(user), AccountCredentialVersion.Compute(user.PasswordHash)));
    }
}
