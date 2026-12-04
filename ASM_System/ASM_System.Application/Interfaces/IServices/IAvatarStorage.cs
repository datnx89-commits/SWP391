using ASM_System.Application.DTOs.Common;

namespace ASM_System.Application.Interfaces.IServices;

public interface IAvatarStorage
{
    Task<Result<string>> SaveAsync(Stream content, CancellationToken cancellationToken = default);
}
