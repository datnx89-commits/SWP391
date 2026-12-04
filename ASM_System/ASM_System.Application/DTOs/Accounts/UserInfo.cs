namespace ASM_System.Application.DTOs.Accounts;

public record UserInfo(long Id, string Username, string Email, string FullName,
    string Status, string? Phone, string? Address, string? Bio, string? AvatarUrl,
    IReadOnlyList<string> Roles);
