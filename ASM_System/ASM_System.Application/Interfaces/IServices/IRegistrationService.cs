using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IRegistrationService
{
    Task<Result> RegisterAsync(RegisterRequest request, string verificationUrl);
    Task<Result> ResendVerificationAsync(string emailAddress, string verificationUrl);
    Task<Result> VerifyEmailAsync(string token);
}
