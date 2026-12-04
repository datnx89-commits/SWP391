using System.Collections.Concurrent;
using ASM_System.Application.Interfaces.IServices;

namespace ASM_System.Tests;

public class FakeFileStorage : IFileStorage
{
    public ConcurrentDictionary<string, byte[]> Files { get; } = new(StringComparer.Ordinal);

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
    {
        var ext = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
        var key = $"{Guid.NewGuid():N}{ext}";
        using var ms = new MemoryStream();
        await content.CopyToAsync(ms, ct);
        Files[key] = ms.ToArray();
        return key;
    }

    public Stream OpenRead(string storageKey)
    {
        if (!Files.TryGetValue(storageKey, out var bytes))
        {
            throw new FileNotFoundException("Not found in FakeFileStorage", storageKey);
        }

        return new MemoryStream(bytes, writable: false);
    }

    public bool Exists(string storageKey) => Files.ContainsKey(storageKey);

    public void Delete(string storageKey) => Files.TryRemove(storageKey, out _);
}

public class FakeClock(DateTime? initialUtc = null) : IClock
{
    public DateTime UtcNow { get; set; } = initialUtc ?? new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
}
