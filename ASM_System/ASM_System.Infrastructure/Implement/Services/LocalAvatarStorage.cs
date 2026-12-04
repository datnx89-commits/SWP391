using ASM_System.Application.DTOs.Common;
using ASM_System.Application.Interfaces.IServices;
using Microsoft.AspNetCore.Hosting;

namespace ASM_System.Infrastructure.Implement.Services;

public sealed class LocalAvatarStorage(IWebHostEnvironment environment) : IAvatarStorage
{
    private const int MaxBytes = 2 * 1024 * 1024;

    public async Task<Result<string>> SaveAsync(Stream content, CancellationToken cancellationToken = default)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await content.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > MaxBytes)
                return Result<string>.Fail("Ảnh đại diện tối đa 2 MB.");
            await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken);
        }

        var bytes = buffer.ToArray();
        var extension = DetectImageExtension(bytes);
        if (extension is null)
            return Result<string>.Fail("Chỉ chấp nhận ảnh JPEG, PNG hoặc WebP.");

        var directory = Path.Combine(environment.WebRootPath, "uploads", "avatars");
        Directory.CreateDirectory(directory);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var filePath = Path.Combine(directory, fileName);
        await File.WriteAllBytesAsync(filePath, bytes, cancellationToken);
        return Result<string>.Ok($"/uploads/avatars/{fileName}");
    }

    private static string? DetectImageExtension(byte[] bytes)
    {
        if (bytes.Length >= 8 && bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }))
            return ".png";
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return ".jpg";
        if (bytes.Length >= 12 && bytes.AsSpan(0, 4).SequenceEqual("RIFF"u8) &&
            bytes.AsSpan(8, 4).SequenceEqual("WEBP"u8))
            return ".webp";
        return null;
    }
}
