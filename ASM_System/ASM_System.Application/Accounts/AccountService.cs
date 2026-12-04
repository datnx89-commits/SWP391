using ASM_System.Domain.Entities;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Application.Accounts;

public sealed class AccountService(IUserRepository users, IPasswordService passwords,
    IAccountTokenService tokens, IEmailSender email) : IAccountService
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
        return Result<LoginInfo>.Ok(new LoginInfo(ToInfo(user), AccountCredentialVersion.Compute(user.PasswordHash)));
    }

    public async Task<Result> RegisterAsync(RegisterRequest request, string verificationUrl)
    {
        if (!email.IsConfigured) return Result.Fail("Chưa cấu hình máy chủ gửi email.");
        if (await users.FindByUsernameAsync(request.Username.Trim()) is not null ||
            await users.FindByEmailAsync(request.Email.Trim()) is not null)
            return Result.Fail("Tên đăng nhập hoặc email đã được sử dụng.");
        if (!ValidPassword(request.Password)) return Result.Fail("Mật khẩu phải có ít nhất 12 ký tự.");

        var now = DateTime.UtcNow;
        var user = new User
        {
            Username = request.Username.Trim(), Email = request.Email.Trim(),
            FullName = request.FullName.Trim(), AccountStatus = "PENDING_VERIFICATION",
            CreatedAt = now, UpdatedAt = now
        };
        user.PasswordHash = passwords.Hash(user, request.Password);
        var token = tokens.Create();
        user.Token = tokens.Hash("verify", token);
        user.TokenExpiresAt = now.AddHours(24);
        var role = await users.FindRoleAsync("ROLE_STUDENT");
        if (role is null) return Result.Fail("Chưa có vai trò ROLE_STUDENT trong Settings.");
        user.UserRoles.Add(new UserRole { RoleId = role.SettingId, AssignedAt = now });
        await users.AddAsync(user);
        await users.SaveAsync();
        return await SendVerificationEmailAsync(user.Email, verificationUrl, token);
    }

    public async Task<Result> ResendVerificationAsync(string emailAddress, string verificationUrl)
    {
        if (!email.IsConfigured) return Result.Fail("Chưa cấu hình máy chủ gửi email.");
        var user = await users.FindByEmailAsync(emailAddress.Trim());
        if (user is null || user.AccountStatus != "PENDING_VERIFICATION") return Result.Ok();

        var token = tokens.Create();
        user.Token = tokens.Hash("verify", token);
        user.TokenExpiresAt = DateTime.UtcNow.AddHours(24);
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return await SendVerificationEmailAsync(user.Email, verificationUrl, token);
    }

    public async Task<Result> VerifyEmailAsync(string token)
    {
        var user = await users.FindByTokenHashAsync(tokens.Hash("verify", token));
        if (user is null || user.TokenExpiresAt <= DateTime.UtcNow || user.AccountStatus != "PENDING_VERIFICATION")
            return Result.Fail("Liên kết xác thực không hợp lệ hoặc đã hết hạn.");
        user.AccountStatus = "ACTIVE";
        user.EmailVerifiedAt = DateTime.UtcNow;
        ClearToken(user);
        await users.SaveAsync();
        return Result.Ok();
    }

    public async Task<Result> RequestPasswordResetAsync(string emailAddress, string resetUrl)
    {
        var user = await users.FindByEmailAsync(emailAddress.Trim());
        if (user is null || user.AccountStatus != "ACTIVE") return Result.Ok();
        if (!email.IsConfigured) return Result.Fail("Chưa cấu hình máy chủ gửi email.");
        var token = tokens.Create();
        user.Token = tokens.Hash("reset", token);
        user.TokenExpiresAt = DateTime.UtcNow.AddMinutes(30);
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        try
        {
            await email.SendAsync(user.Email, "Đặt lại mật khẩu AMS", $"Mở liên kết này trong 30 phút để đặt lại mật khẩu: {resetUrl}?token={Uri.EscapeDataString(token)}");
            return Result.Ok();
        }
        catch (System.Net.Mail.SmtpException)
        {
            return Result.Fail("Không thể gửi email lúc này. Vui lòng thử lại sau.");
        }
    }

    public async Task<Result> ResetPasswordAsync(string token, string newPassword)
    {
        if (!ValidPassword(newPassword)) return Result.Fail("Mật khẩu phải có ít nhất 12 ký tự.");
        var user = await users.FindByTokenHashAsync(tokens.Hash("reset", token));
        if (user is null || user.TokenExpiresAt <= DateTime.UtcNow || user.AccountStatus != "ACTIVE")
            return Result.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
        user.PasswordHash = passwords.Hash(user, newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        ClearToken(user);
        await users.SaveAsync();
        return Result.Ok();
    }

    public async Task<UserInfo?> GetProfileAsync(long userId)
    {
        var user = await users.FindByIdAsync(userId);
        return user is null ? null : ToInfo(user);
    }

    public async Task<Result> UpdateProfileAsync(long userId, ProfileUpdate update)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null) return Result.Fail("Không tìm thấy tài khoản.");
        user.FullName = update.FullName.Trim();
        user.Phone = update.Phone?.Trim();
        user.Address = update.Address?.Trim();
        user.Bio = update.Bio?.Trim();
        user.AvatarUrl = update.AvatarUrl?.Trim();
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }

    public async Task<Result> ChangePasswordAsync(long userId, string currentPassword, string newPassword)
    {
        var user = await users.FindByIdAsync(userId);
        if (user is null || !passwords.Verify(user, currentPassword)) return Result.Fail("Mật khẩu hiện tại không đúng.");
        if (!ValidPassword(newPassword)) return Result.Fail("Mật khẩu mới phải có ít nhất 12 ký tự.");
        user.PasswordHash = passwords.Hash(user, newPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }

    internal static bool ValidPassword(string password) => password.Length >= 12;

    private async Task<Result> SendVerificationEmailAsync(string recipient, string verificationUrl, string token)
    {
        try
        {
            await email.SendAsync(recipient, "Xác thực tài khoản AMS", $"Mở liên kết này trong 24 giờ để xác thực tài khoản: {verificationUrl}?token={Uri.EscapeDataString(token)}");
            return Result.Ok();
        }
        catch (System.Net.Mail.SmtpException)
        {
            return Result.Fail("Tài khoản đã được lưu nhưng chưa gửi được email. Hãy dùng chức năng gửi lại email xác thực.");
        }
    }
    internal static UserInfo ToInfo(User user) => new(user.UserId, user.Username, user.Email,
        user.FullName, user.AccountStatus, user.Phone, user.Address, user.Bio, user.AvatarUrl,
        user.UserRoles.Select(x => x.Role.SettingKey).ToArray());

    private static void ClearToken(User user)
    {
        user.Token = null;
        user.TokenExpiresAt = null;
        user.UpdatedAt = DateTime.UtcNow;
    }
}
