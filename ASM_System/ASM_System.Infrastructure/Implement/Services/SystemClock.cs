using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.Infrastructure.Implement.Services;

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
