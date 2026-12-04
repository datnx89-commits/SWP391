using System.IO.Compression;
using ASM_System.Application.Common;
using Microsoft.AspNetCore.Http;

namespace ASM_System.Infrastructure.Implement.Services;

public static class SubmissionFileValidator
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".doc", ".docx", ".pdf", ".xls", ".xlsx",
        ".jpg", ".jpeg", ".png", ".gif",
        ".mp3", ".mp4", ".zip", ".7z", ".pptx", ".txt"
    };

    public static string ValidateExtension(string? originalFileName)
    {
        if (string.IsNullOrWhiteSpace(originalFileName))
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubFileTypeNotAllowed);
        }

        var ext = Path.GetExtension(originalFileName.Trim());
        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubFileTypeNotAllowed);
        }

        return ext.ToLowerInvariant();
    }

    public static void ValidateSize(long length, long maxBytes)
    {
        if (length > maxBytes)
        {
            throw new AppException(StatusCodes.Status413PayloadTooLarge, Messages.SubFileTooLarge);
        }
    }

    public static void ValidateZipContent(Stream zipStream)
    {
        try
        {
            if (zipStream.CanSeek)
            {
                zipStream.Position = 0;
            }

            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);
            foreach (var entry in archive.Entries)
            {
                if (entry.FullName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                {
                    throw new AppException(StatusCodes.Status400BadRequest, Messages.SubZipContainsExe);
                }
            }

            if (zipStream.CanSeek)
            {
                zipStream.Position = 0;
            }
        }
        catch (InvalidDataException)
        {
            throw new AppException(StatusCodes.Status400BadRequest, Messages.SubFileTypeNotAllowed, "Invalid ZIP archive.");
        }
    }

    public static string Validate(string? originalFileName, long length, long maxBytes, Stream? contentStream = null)
    {
        var ext = ValidateExtension(originalFileName);
        ValidateSize(length, maxBytes);

        // Note: .7z archive contents are not inspected; only .zip entries are scanned per BR-SUB-06.
        if (ext == ".zip" && contentStream is not null)
        {
            ValidateZipContent(contentStream);
        }

        return ext;
    }
}
