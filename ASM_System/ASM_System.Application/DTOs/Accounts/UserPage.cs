namespace ASM_System.Application.DTOs.Accounts;

public record UserPage(IReadOnlyList<UserInfo> Users, int Page, int PageSize, int Total);
