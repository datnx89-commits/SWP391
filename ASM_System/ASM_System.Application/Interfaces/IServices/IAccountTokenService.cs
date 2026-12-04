namespace ASM_System.Application.Interfaces.IServices;

public interface IAccountTokenService
{
    string Create();
    string Hash(string purpose, string token);
}
