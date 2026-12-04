using ASM_System.Application.Common;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ASM_System.Infrastructure.Implement.Services;

public class DiskFileStorage : IFileStorage
{
    private readonly string _rootDir;

    public DiskFileStorage(IConfiguration configuration)
    {
        var configured = configuration["Storage:Root"];
        if (string.IsNullOrWhiteSpace(configured))
        {
            configured = "./storage";
        }

        _rootDir = Path.GetFullPath(Path.Combine(configured, "assignments"));
    }

    public async Task<string> SaveAsync(Stream content, string extension, CancellationToken ct = default)
    {
        try
        {
            Directory.CreateDirectory(_rootDir);
        }
        catch (Exception)
        {
            throw new AppException(StatusCodes.Status500InternalServerError, Messages.SubStoragePathError);
        }

        var normalizedExt = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
        var key = $"{Guid.NewGuid():N}{normalizedExt}";
        var fullPath = ResolveSafePath(key);

        await using var target = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);
        await content.CopyToAsync(target, ct);

        return key;
    }

    public Stream OpenRead(string storageKey)
    {
        var fullPath = ResolveSafePath(storageKey);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("Submission file not found on storage.", storageKey);
        }

        return new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true);
    }

    public bool Exists(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || !IsSafeKey(storageKey))
        {
            return false;
        }

        return File.Exists(ResolveSafePath(storageKey));
    }

    public void Delete(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || !IsSafeKey(storageKey))
        {
            return;
        }

        var fullPath = ResolveSafePath(storageKey);
        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private string ResolveSafePath(string storageKey)
    {
        if (!IsSafeKey(storageKey))
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubFileMissingOnServer);
        }

        var combined = Path.GetFullPath(Path.Combine(_rootDir, storageKey));
        if (!combined.StartsWith(_rootDir, StringComparison.OrdinalIgnoreCase))
        {
            throw new AppException(StatusCodes.Status404NotFound, Messages.SubFileMissingOnServer);
        }

        return combined;
    }

    private static bool IsSafeKey(string key) =>
        !string.IsNullOrWhiteSpace(key)
        && !key.Contains("..", StringComparison.Ordinal)
        && !key.Contains('/')
        && !key.Contains('\\');
}
