using System.Security.Cryptography;
using System.Text;

namespace ASM_System.Application.Accounts;

public static class AccountCredentialVersion
{
    public static string Compute(string passwordHash) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(passwordHash)));
}
