using System.Security.Claims;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.API.Services;

public class CurrentUserService(
    IHttpContextAccessor httpContextAccessor,
    IHostEnvironment hostEnvironment,
    IConfiguration configuration) : ICurrentUserService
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
        if (user?.Identity?.IsAuthenticated == true)
        {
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

        // Local development fallback before JWT Authentication middleware is wired on merge.
        if (hostEnvironment.IsDevelopment())
        {
            var devAdminId = configuration.GetValue<long?>("DevAuth:AdminId");
            if (devAdminId.HasValue && devAdminId.Value > 0)
            {
                return devAdminId.Value;
            }

            var devLecturerId = configuration.GetValue<long?>("DevAuth:LecturerId");
            if (devLecturerId.HasValue && devLecturerId.Value > 0)
            {
                return devLecturerId.Value;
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
        if (IsAuthenticated() && allowedRoles.Length > 0 && !allowedRoles.Any(IsInRole))
        {
            return UserAccessResult.Denied(
                StatusCodes.Status403Forbidden,
                "MSG-AUTH-02",
                "Access denied. You do not have permission to access this resource.");
        }

        long? currentUserId = null;

        if (IsAuthenticated())
        {
            currentUserId = GetCurrentUserId();
        }
        else if (hostEnvironment.IsDevelopment())
        {
            if (allowedRoles.Any(r => string.Equals(r, "ROLE_ADMINISTRATOR", StringComparison.OrdinalIgnoreCase)))
            {
                currentUserId = configuration.GetValue<long?>("DevAuth:AdminId");
            }
            else if (allowedRoles.Any(r => string.Equals(r, "ROLE_LECTURER", StringComparison.OrdinalIgnoreCase)))
            {
                currentUserId = configuration.GetValue<long?>("DevAuth:LecturerId");
            }
            else
            {
                currentUserId = GetCurrentUserId();
            }
        }

        if (!currentUserId.HasValue || currentUserId.Value <= 0)
        var currentUserId = GetCurrentUserId();
        if (!currentUserId.HasValue)
        {
            return UserAccessResult.Denied(
                StatusCodes.Status401Unauthorized,
                "MSG-AUTH-01",
                "Unauthorized. Token is missing, invalid, or expired.");
        }

        return UserAccessResult.Allowed(currentUserId.Value);
    }
}
