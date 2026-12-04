using ASM_System.Application.Interfaces.IServices;
using ASM_System.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class PasswordService : IPasswordService
{
    private readonly PasswordHasher<User> _hasher = new();
    public string Hash(User user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(User user, string password)
    {
        try { return _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed; }
        catch (FormatException) { return false; }
    }
}
