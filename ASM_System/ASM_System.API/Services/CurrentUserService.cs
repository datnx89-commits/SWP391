using System.Security.Claims;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.API.Services;

public class CurrentUserService(
    IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private static readonly string[] UserIdClaimTypes =
    {
        ClaimTypes.NameIdentifier,
        "userId",
        "sub"
    };

    private static readonly string[] RoleClaimTypes =
    {
        ClaimTypes.Role,
        "role",
        "roles"
    };

    public bool IsAuthenticated()
    {
        return httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;
    }

    public long? GetCurrentUserId()
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        foreach (var claimType in UserIdClaimTypes)
        {
            var rawValue = user.FindFirst(claimType)?.Value;
            if (long.TryParse(rawValue, out var parsedId) && parsedId > 0)
            {
                return parsedId;
            }
        }

        return null;
    }

    public bool IsInRole(string role)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        if (user.IsInRole(role))
        {
            return true;
        }

        return RoleClaimTypes.Any(claimType =>
            user.FindAll(claimType).Any(c =>
                string.Equals(c.Value, role, StringComparison.OrdinalIgnoreCase)));
    }

    public UserAccessResult AuthorizeRoles(params string[] allowedRoles)
    {
        if (!IsAuthenticated())
        {
            return UserAccessResult.Denied(
                StatusCodes.Status401Unauthorized,
                "MSG-AUTH-01",
                "Unauthorized. Token is missing, invalid, or expired.");
        }

        var currentUserId = GetCurrentUserId();
        if (!currentUserId.HasValue || currentUserId.Value <= 0)
        {
            return UserAccessResult.Denied(
                StatusCodes.Status401Unauthorized,
                "MSG-AUTH-01",
                "Unauthorized. Token is missing, invalid, or expired.");
        }

        if (allowedRoles.Length > 0 && !allowedRoles.Any(IsInRole))
        {
            return UserAccessResult.Denied(
                StatusCodes.Status403Forbidden,
                "MSG-AUTH-02",
                "Access denied. You do not have permission to access this resource.");
        }

        return UserAccessResult.Allowed(currentUserId.Value);
    }
}
