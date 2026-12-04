using System.Security.Claims;
using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.API.Services;

public class CurrentUserService(
    IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private static readonly string[] UserIdClaimTypes =
    [
        ClaimTypes.NameIdentifier,
        "userId",
        "sub"
    ];

    private static readonly string[] RoleClaimTypes =
    [
        ClaimTypes.Role,
        "role",
        "roles"
    ];

    public bool IsAuthenticated() =>
        httpContextAccessor.HttpContext?.User?.Identity?.IsAuthenticated == true;

    public long? GetCurrentUserId()
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            foreach (var claimType in UserIdClaimTypes)
            {
                var raw = user.FindFirst(claimType)?.Value;
                if (long.TryParse(raw, out var id) && id > 0)
                {
                    return id;
                }
            }

            return null;
        }

        foreach (var claimType in UserIdClaimTypes)
        {
            var headerId = httpContextAccessor.HttpContext?.Request.Headers["X-Dev-User-Id"].FirstOrDefault();
            if (long.TryParse(headerId, out var fromHeader) && fromHeader > 0)
            {
                return fromHeader;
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
        if (IsAuthenticated())
        {
            if (allowedRoles.Length > 0 && !allowedRoles.Any(IsInRole))
            {
                return UserAccessResult.Denied(
                    StatusCodes.Status403Forbidden,
                    Messages.AuthForbidden,
                    Messages.Get(Messages.AuthForbidden));
            }

            var userId = GetCurrentUserId();
            return userId.HasValue
                ? UserAccessResult.Allowed(userId.Value)
                : UserAccessResult.Denied(
                    StatusCodes.Status401Unauthorized,
                    Messages.AuthUnauthorized,
                    Messages.Get(Messages.AuthUnauthorized));
        }

        if (hostEnvironment.IsDevelopment())
        {
            var fallbackId = ResolveDevFallbackUserId(allowedRoles);
            if (fallbackId.HasValue)
            {
                return UserAccessResult.Allowed(fallbackId.Value);
            }
        }

        return UserAccessResult.Denied(
            StatusCodes.Status401Unauthorized,
            Messages.AuthUnauthorized,
            Messages.Get(Messages.AuthUnauthorized));
    }

    private long? ResolveDevFallbackUserId(string[] allowedRoles)
    {
        var fromHeader = GetCurrentUserId();
        if (fromHeader.HasValue)
        {
            return fromHeader.Value;
        }

        if (allowedRoles.Any(r => r.Contains("ADMINISTRATOR", StringComparison.OrdinalIgnoreCase)))
        {
            var adminId = configuration.GetValue<long?>("DevAuth:AdminId");
            if (adminId > 0) return adminId;
        }

        if (allowedRoles.Any(r => r.Contains("STUDENT", StringComparison.OrdinalIgnoreCase)))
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
            var studentId = configuration.GetValue<long?>("DevAuth:StudentId");
            if (studentId > 0) return studentId;
        }

        if (allowedRoles.Any(r => r.Contains("LECTURER", StringComparison.OrdinalIgnoreCase)))
        {
            var lecturerId = configuration.GetValue<long?>("DevAuth:LecturerId");
            if (lecturerId > 0) return lecturerId;
        }

        return null;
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
