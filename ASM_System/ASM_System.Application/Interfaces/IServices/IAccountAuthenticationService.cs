using ASM_System.Application.DTOs.Accounts;
using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IAccountAuthenticationService
{
    Task<Result<LoginInfo>> LoginAsync(string identifier, string password);
}
