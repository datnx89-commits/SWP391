using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IPasswordResetService
{
    Task<Result> RequestPasswordResetAsync(string email, string resetUrl);
    Task<Result> ResetPasswordAsync(string token, string newPassword);
}
