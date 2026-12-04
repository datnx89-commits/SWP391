using System.Security.Cryptography;
using System.Text;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class AccountTokenService : IAccountTokenService
{
    public string Create() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public string Hash(string purpose, string token) =>
        purpose + ":" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
