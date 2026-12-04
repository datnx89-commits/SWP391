using System.Net.Mail;
using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class RegistrationService(IUserRepository users, IPasswordService passwords,
    IAccountTokenService tokens, IEmailSender email) : IRegistrationService
{
    public async Task<Result> RegisterAsync(RegisterRequest request, string verificationUrl)
    {
        if (!email.IsConfigured) return Result.Fail("Chưa cấu hình máy chủ gửi email.");
        if (await users.FindByUsernameAsync(request.Username.Trim()) is not null ||
            await users.FindByEmailAsync(request.Email.Trim()) is not null)
            return Result.Fail("Tên đăng nhập hoặc email đã được sử dụng.");
        if (!PasswordRules.IsValid(request.Password))
            return Result.Fail("Mật khẩu phải có ít nhất 12 ký tự.");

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
        user.Token = null;
        user.TokenExpiresAt = null;
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }

    private async Task<Result> SendVerificationEmailAsync(string recipient, string verificationUrl, string token)
    {
        try
        {
            await email.SendAsync(recipient, "Xác thực tài khoản AMS",
                $"Mở liên kết này trong 24 giờ để xác thực tài khoản: {verificationUrl}?token={Uri.EscapeDataString(token)}");
            return Result.Ok();
        }
        catch (SmtpException)
        {
            return Result.Fail("Tài khoản đã được lưu nhưng chưa gửi được email. Hãy dùng chức năng gửi lại email xác thực.");
        }
    }
}
