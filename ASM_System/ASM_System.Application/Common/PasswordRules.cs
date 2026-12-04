namespace ASM_System.Application.Common;

public static class PasswordRules
{
    public static bool IsValid(string password) => password.Length >= 12;
}
