namespace ASM_System.Application.Interfaces.IServices;

public interface IClock
{
    DateTime UtcNow { get; }
}

public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default);
    Stream OpenRead(string storageKey);
    bool Exists(string storageKey);
    void Delete(string storageKey);
}
