using ASM_System.Application.DTOs.Accounts;

namespace ASM_System.Web.Services.Interfaces;

public interface IAccountSessionService
{
    Task SignInAsync(HttpContext context, LoginInfo login);
    Task SignOutAsync(HttpContext context);
}
