using System.Net.Mail;
using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IRepositories;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class PasswordResetService(IUserRepository users, IPasswordService passwords,
    IAccountTokenService tokens, IEmailSender email) : IPasswordResetService
{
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
            await email.SendAsync(user.Email, "Đặt lại mật khẩu AMS",
                $"Mở liên kết này trong 30 phút để đặt lại mật khẩu: {resetUrl}?token={Uri.EscapeDataString(token)}");
            return Result.Ok();
        }
        catch (SmtpException)
        {
            return Result.Fail("Không thể gửi email lúc này. Vui lòng thử lại sau.");
        }
    }

    public async Task<Result> ResetPasswordAsync(string token, string newPassword)
    {
        if (!PasswordRules.IsValid(newPassword))
            return Result.Fail("Mật khẩu phải có ít nhất 12 ký tự.");
        var user = await users.FindByTokenHashAsync(tokens.Hash("reset", token));
        if (user is null || user.TokenExpiresAt <= DateTime.UtcNow || user.AccountStatus != "ACTIVE")
            return Result.Fail("Liên kết đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");

        user.PasswordHash = passwords.Hash(user, newPassword);
        user.Token = null;
        user.TokenExpiresAt = null;
        user.UpdatedAt = DateTime.UtcNow;
        await users.SaveAsync();
        return Result.Ok();
    }
}
