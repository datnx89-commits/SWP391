using ASM_System.Domain.Entities;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Application.Accounts;

public record Result(bool Success, string? Error = null)
{
    public static Result Ok() => new(true);
    public static Result Fail(string error) => new(false, error);
}

public record Result<T>(T? Value, string? Error = null)
{
    public bool Success => Error is null;
    public static Result<T> Ok(T value) => new(value);
    public static Result<T> Fail(string error) => new(default, error);
}

public record UserInfo(long Id, string Username, string Email, string FullName,
    string Status, string? Phone, string? Address, string? Bio, string? AvatarUrl,
    IReadOnlyList<string> Roles);
public record LoginInfo(UserInfo User, string CredentialVersion);

public record RegisterRequest(string Username, string Email, string Password, string FullName);
public record ProfileUpdate(string FullName, string? Phone, string? Address, string? Bio, string? AvatarUrl);
public record AdminUserUpdate(string FullName, string Email, string Role);
public record UserPage(IReadOnlyList<UserInfo> Users, int Page, int PageSize, int Total);
public record AdminStats(int Users, int ActiveUsers, int PendingUsers,
    int Classes, int Assignments, int Groups);

public interface IUserRepository
{
    Task<User?> FindByIdAsync(long id);
    Task<User?> FindByIdentifierAsync(string identifier);
    Task<User?> FindByUsernameAsync(string username);
    Task<User?> FindByEmailAsync(string email);
    Task<User?> FindByTokenHashAsync(string hash);
    Task<Setting?> FindRoleAsync(string roleKey);
    Task<(IReadOnlyList<User> Users, int Total)> SearchAsync(string? query, string? status, int page, int pageSize);
    Task<AdminStats> GetStatsAsync();
    Task AddAsync(User user);
    Task SaveAsync();
}

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}

public interface IAccountTokenService
{
    string Create();
    string Hash(string purpose, string token);
}

public interface IEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string recipient, string subject, string body);
}

public interface IAvatarStorage
{
    Task<Result<string>> SaveAsync(Stream content, CancellationToken cancellationToken = default);
}

public interface IAccountService
{
    Task<Result<LoginInfo>> LoginAsync(string identifier, string password);
    Task<Result> RegisterAsync(RegisterRequest request, string verificationUrl);
    Task<Result> ResendVerificationAsync(string emailAddress, string verificationUrl);
    Task<Result> VerifyEmailAsync(string token);
    Task<Result> RequestPasswordResetAsync(string email, string resetUrl);
    Task<Result> ResetPasswordAsync(string token, string newPassword);
    Task<UserInfo?> GetProfileAsync(long userId);
    Task<Result> UpdateProfileAsync(long userId, ProfileUpdate update);
    Task<Result> ChangePasswordAsync(long userId, string currentPassword, string newPassword);
}

public interface IAdminUserService
{
    Task<UserPage> SearchAsync(string? query, string? status, int page);
    Task<AdminStats> GetStatsAsync();
    Task<UserInfo?> GetAsync(long userId);
    Task<Result> CreateAsync(RegisterRequest request, string role);
    Task<Result> UpdateAsync(long userId, AdminUserUpdate update, long actorId);
    Task<Result> ChangeStatusAsync(long userId, bool active, long actorId);
    Task<Result> ResetPasswordAsync(long userId, string newPassword);
}
