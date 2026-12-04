using ASM_System.Domain.Entities;

namespace ASM_System.Application.Interfaces.IServices;

public interface IPasswordService
{
    string Hash(User user, string password);
    bool Verify(User user, string password);
}
