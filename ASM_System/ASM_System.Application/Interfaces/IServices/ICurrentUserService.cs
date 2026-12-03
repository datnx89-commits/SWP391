using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface ICurrentUserService
{
    long? GetCurrentUserId();
    bool IsAuthenticated();
    bool IsInRole(string role);
    UserAccessResult AuthorizeRoles(params string[] allowedRoles);
}
