using System.Security.Cryptography;
using System.Text;
using ASM_System.Application.Accounts;

namespace ASM_System.Infrastructure.Accounts;

public sealed class AccountTokenService : IAccountTokenService
{
    public string Create() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public string Hash(string purpose, string token) =>
        purpose + ":" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
