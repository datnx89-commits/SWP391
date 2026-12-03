using System.IO.Compression;
using System.Text;
using ASM_System.Application.Common;
using ASM_System.Infrastructure.Implement.Services;
using FluentAssertions;

namespace ASM_System.Tests.Services;

public class FileValidatorTests
{
    private const long MaxBytes = 500L * 1024 * 1024;

    [Theory]
    [InlineData("report.doc", ".doc")]
    [InlineData("report.docx", ".docx")]
    [InlineData("report.pdf", ".pdf")]
    [InlineData("REPORT.PDF", ".pdf")]
    [InlineData("sheet.xls", ".xls")]
    [InlineData("sheet.xlsx", ".xlsx")]
    [InlineData("photo.jpg", ".jpg")]
    [InlineData("photo.jpeg", ".jpeg")]
    [InlineData("photo.png", ".png")]
    [InlineData("anim.gif", ".gif")]
    [InlineData("audio.mp3", ".mp3")]
    [InlineData("video.mp4", ".mp4")]
    [InlineData("bundle.zip", ".zip")]
    [InlineData("bundle.7z", ".7z")]
    [InlineData("slides.pptx", ".pptx")]
    [InlineData("notes.txt", ".txt")]
    public void Validate_AllowedExtensions_Passes(string fileName, string expectedExt)
    {
        var ext = SubmissionFileValidator.ValidateExtension(fileName);
        ext.Should().Be(expectedExt);
    }

    [Theory]
    [InlineData("malware.exe")]
    [InlineData("script.bat")]
    [InlineData("app.js")]
    [InlineData("archive.rar")]
    [InlineData("noextension")]
    [InlineData("")]
    public void Validate_DisallowedExtensions_ThrowsBadRequest(string fileName)
    {
        var act = () => SubmissionFileValidator.ValidateExtension(fileName);
        act.Should().Throw<AppException>()
            .Which.Should().Match<AppException>(e =>
                e.StatusCode == 400 && e.MessageCode == Messages.SubFileTypeNotAllowed);
    }

    [Fact]
    public void Validate_TooLarge_Throws413()
    {
        var act = () => SubmissionFileValidator.ValidateSize(MaxBytes + 1, MaxBytes);
        act.Should().Throw<AppException>()
            .Which.Should().Match<AppException>(e =>
                e.StatusCode == 413 && e.MessageCode == Messages.SubFileTooLarge);
    }

    [Fact]
    public void Validate_ExactMaxSize_Passes()
    {
        var act = () => SubmissionFileValidator.ValidateSize(MaxBytes, MaxBytes);
        act.Should().NotThrow();
    }

    [Fact]
    public void Validate_ZipWithExe_Throws400()
    {
        using var ms = BuildZip(("docs/readme.txt", "ok"), ("bin/Setup.EXE", "mz"));

        var act = () => SubmissionFileValidator.Validate("submission.zip", ms.Length, MaxBytes, ms);
        act.Should().Throw<AppException>()
            .Which.Should().Match<AppException>(e =>
                e.StatusCode == 400 && e.MessageCode == Messages.SubZipContainsExe);
    }

    [Fact]
    public void Validate_ZipClean_Passes()
    {
        using var ms = BuildZip(("docs/readme.txt", "ok"), ("src/Main.cs", "class A {}"));

        var act = () => SubmissionFileValidator.Validate("submission.zip", ms.Length, MaxBytes, ms);
        act.Should().NotThrow();
    }

    private static MemoryStream BuildZip(params (string EntryName, string Content)[] entries)
    {
        var ms = new MemoryStream();
        using (var archive = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, content) in entries)
            {
                var entry = archive.CreateEntry(name);
                using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                writer.Write(content);
            }
        }
        ms.Position = 0;
        return ms;
    }
}
