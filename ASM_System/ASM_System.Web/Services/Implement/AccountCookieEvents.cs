using System.Security.Claims;
using ASM_System.Application.Common;
using ASM_System.Application.Interfaces.IRepositories;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace ASM_System.Web.Services.Implement;

public sealed class AccountCookieEvents(IUserRepository users) : CookieAuthenticationEvents
{
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = long.TryParse(idText, out var id) ? await users.FindByIdAsync(id) : null;
        var cookieRoles = context.Principal?.FindAll(ClaimTypes.Role).Select(x => x.Value).Order().ToArray() ?? [];
        var currentRoles = user?.UserRoles.Select(x => x.Role.SettingKey).Order().ToArray() ?? [];
        var cookieCredentialVersion = context.Principal?.FindFirstValue("ams:credential-version");
        if (user?.AccountStatus == "ACTIVE" && cookieRoles.SequenceEqual(currentRoles) &&
            cookieCredentialVersion == AccountCredentialVersion.Compute(user.PasswordHash)) return;
        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
