using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface ICurrentUserService
{
    bool IsAuthenticated();
    long? GetCurrentUserId();
    bool IsInRole(string role);
    UserAccessResult AuthorizeRoles(params string[] allowedRoles);
}

public interface IClock
{
    DateTime UtcNow { get; }
}

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);
    Stream OpenRead(string storageKey);
    bool Exists(string storageKey);
    void Delete(string storageKey);
}
