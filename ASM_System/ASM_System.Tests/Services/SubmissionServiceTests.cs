using System.IO.Compression;
using System.Text;
using ASM_System.Application.Common;
using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using ASM_System.Infrastructure.Implement.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ASM_System.Tests.Services;

[Collection("SqlServerDb")]
public class SubmissionServiceTests(TestDbFixture fixture)
{
    private (SubmissionService Svc, AppDbContext Db, FakeFileStorage Storage, FakeClock Clock) CreateSut(
        DateTime? nowUtc = null,
        long maxBytes = 500L * 1024 * 1024)
    {
        var db = fixture.CreateDbContext();
        var storage = new FakeFileStorage();
        var clock = new FakeClock(nowUtc ?? new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:MaxSubmissionBytes"] = maxBytes.ToString()
            })
            .Build();
        var peer = new PeerVoteService(db, clock);
        var svc = new SubmissionService(db, storage, clock, peer, config);
        return (svc, db, storage, clock);
    }

    // List & Detail

    [Fact]
    public async System.Threading.Tasks.Task ListForStudent_OnlyEnrolledNonDraft()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;

        var openSc = await SeedBuilder.CreateScenarioAsync(db, status: "OPEN");
        var draftTpl = new AssignmentTemplate
        {
            SubjectId = 5,
            CreatedBySubjectManagerId = 2,
            Title = $"Draft-{Guid.NewGuid():N}"[..20],
            Description = "Draft",
            Weight = 10,
            SubmissionType = "GROUP"
        };
        db.AssignmentTemplates.Add(draftTpl);
        await db.SaveChangesAsync();
        db.Assignments.Add(new Assignment
        {
            ClassId = openSc.Class.ClassId,
            TemplateId = draftTpl.TemplateId,
            PublishedByTeacherId = openSc.Lecturer.UserId,
            OpenAt = new DateTime(2026, 11, 1),
            DueAt = new DateTime(2026, 12, 20),
            Status = "DRAFT"
        });
        await db.SaveChangesAsync();

        var resEnrolled = await svc.ListForStudentAsync(openSc.Student1.UserId, openSc.Class.ClassId, null, null);
        resEnrolled.Data!.Items.Should().ContainSingle(x => x.AssignmentId == openSc.Assignment.AssignmentId);

        var actDropped = () => svc.ListForStudentAsync(openSc.DroppedStudent.UserId, openSc.Class.ClassId, null, null);
        await actDropped.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 403 && e.MessageCode == Messages.AuthForbidden);
    }

    [Fact]
    public async System.Threading.Tasks.Task ListForStudent_FilterStatusSearch_Paginates10()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;

        var sc = await SeedBuilder.CreateScenarioAsync(db, status: "OPEN");
        for (var i = 0; i < 11; i++)
        {
            var tpl = new AssignmentTemplate
            {
                SubjectId = 5,
                CreatedBySubjectManagerId = 2,
                Title = $"PageItem-{i:D2}-{Guid.NewGuid():N}"[..24],
                Description = "desc",
                Weight = 5,
                SubmissionType = "GROUP"
            };
            db.AssignmentTemplates.Add(tpl);
            await db.SaveChangesAsync();
            db.Assignments.Add(new Assignment
            {
                ClassId = sc.Class.ClassId,
                TemplateId = tpl.TemplateId,
                PublishedByTeacherId = sc.Lecturer.UserId,
                OpenAt = new DateTime(2026, 11, 1),
                DueAt = new DateTime(2026, 12, 25),
                Status = i == 0 ? "CLOSED" : "OPEN"
            });
        }
        await db.SaveChangesAsync();

        var page1 = await svc.ListForStudentAsync(sc.Student1.UserId, sc.Class.ClassId, "OPEN", "PageItem", 1, 10);
        page1.Data!.Items.Should().HaveCount(10);
        page1.Data.Pagination.TotalItems.Should().Be(10);
        page1.Data.Pagination.TotalPages.Should().Be(1);

        var closed = await svc.ListForStudentAsync(sc.Student1.UserId, sc.Class.ClassId, "CLOSED", "PageItem", 1, 10);
        closed.Data!.Items.Should().HaveCount(1);
    }

    [Fact]
    public async System.Threading.Tasks.Task Detail_OtherClassOrDropped_NotFound()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;

        var sc = await SeedBuilder.CreateScenarioAsync(db, status: "OPEN");

        var actDropped = () => svc.GetDetailForStudentAsync(sc.DroppedStudent.UserId, sc.Assignment.AssignmentId);
        await actDropped.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 404 && e.MessageCode == Messages.SubNotFound);
    }

    [Theory]
    [InlineData("OPEN", -2, 2, true, null, true, null)]
    [InlineData("CLOSED", -2, 2, true, null, false, Messages.SubWindowClosedReason)]
    [InlineData("OPEN", -5, -1, true, null, false, Messages.SubWindowClosedReason)]
    [InlineData("OPEN", 1, 5, true, null, false, Messages.SubNotOpenYetReason)]
    [InlineData("OPEN", -2, 2, false, null, false, Messages.SubGroupRequired)]
    [InlineData("OPEN", -2, 2, true, 8.5, false, Messages.SubAlreadyGraded)]
    public async System.Threading.Tasks.Task Detail_CanSubmit_Matrix(
        string status, int openOffsetDays, int dueOffsetDays, bool hasGroup, double? score, bool expectedCanSubmit, string? expectedReason)
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var (svc, db, _, _) = CreateSut(now);
        await using var _ = db;

        var sc = await SeedBuilder.CreateScenarioAsync(
            db,
            submissionType: "GROUP",
            status: status,
            openAt: now.AddDays(openOffsetDays),
            dueAt: now.AddDays(dueOffsetDays),
            linkGroupToAssignment: hasGroup,
            submissionVersionNo: score.HasValue ? 1 : 0,
            finalScore: score.HasValue ? (decimal)score.Value : null);

        var detail = await svc.GetDetailForStudentAsync(sc.Student1.UserId, sc.Assignment.AssignmentId);
        detail.CanSubmit.Should().Be(expectedCanSubmit);
        detail.CanSubmitReasonCode.Should().Be(expectedReason);
    }

    [Fact]
    public async System.Threading.Tasks.Task Individual_Detail_CreatesSoloGroup_AndReusesInSameClass()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;

        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "INDIVIDUAL", status: "OPEN", linkGroupToAssignment: false);

        var detail1 = await svc.GetDetailForStudentAsync(sc.Student1.UserId, sc.Assignment.AssignmentId);
        detail1.Group.Should().NotBeNull();
        detail1.Group!.GroupName.Should().Be($"SOLO-{sc.Student1.Username}");
        detail1.Group.Members.Should().ContainSingle(m => m.StudentId == sc.Student1.UserId);
        detail1.CanSubmit.Should().BeTrue();

        // Second INDIVIDUAL assignment in same class should reuse the exact same solo group
        var tpl2 = new AssignmentTemplate
        {
            SubjectId = 5,
            CreatedBySubjectManagerId = 2,
            Title = $"Solo2-{Guid.NewGuid():N}"[..20],
            Description = "Solo 2",
            Weight = 20,
            SubmissionType = "INDIVIDUAL"
        };
        db.AssignmentTemplates.Add(tpl2);
        await db.SaveChangesAsync();
        var a2 = new Assignment
        {
            ClassId = sc.Class.ClassId,
            TemplateId = tpl2.TemplateId,
            PublishedByTeacherId = sc.Lecturer.UserId,
            OpenAt = new DateTime(2026, 11, 1),
            DueAt = new DateTime(2026, 12, 20),
            Status = "OPEN"
        };
        db.Assignments.Add(a2);
        await db.SaveChangesAsync();

        var detail2 = await svc.GetDetailForStudentAsync(sc.Student1.UserId, a2.AssignmentId);
        detail2.Group!.GroupId.Should().Be(detail1.Group.GroupId);
    }

    [Fact]
    public async System.Threading.Tasks.Task Individual_Dropped_NoSoloGroupCreated()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;

        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "INDIVIDUAL", status: "OPEN", linkGroupToAssignment: false);

        var act = () => svc.GetDetailForStudentAsync(sc.DroppedStudent.UserId, sc.Assignment.AssignmentId);
        await act.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 404);

        var soloExists = await db.Groups.AnyAsync(g =>
            g.ClassId == sc.Class.ClassId && g.GroupName == $"SOLO-{sc.DroppedStudent.Username}");
        soloExists.Should().BeFalse();
    }

    // Submit & Resubmit

    [Fact]
    public async System.Threading.Tasks.Task Submit_NotEnrolledOrDropped_NotFound()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db);

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes("pdf"));
        var act = () => svc.SubmitAsync(sc.DroppedStudent.UserId, sc.Assignment.AssignmentId, ms, "a.pdf", ms.Length, "note");
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 404 && e.MessageCode == Messages.SubNotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task Submit_GroupAssignment_NoGroup_Conflict()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "GROUP", linkGroupToAssignment: false);

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes("pdf"));
        var act = () => svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms, "a.pdf", ms.Length, "note");
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 409 && e.MessageCode == Messages.SubGroupRequired);
    }

    [Theory]
    [InlineData("CLOSED", -2, 2, false)]
    [InlineData("OPEN", 1, 5, false)]
    [InlineData("OPEN", -5, -1, false)]
    [InlineData("OPEN", -5, 0, true)] // exact dueAt is allowed (BR_STUD_02)
    public async System.Threading.Tasks.Task Submit_WindowCheck(string status, int openDays, int dueDays, bool shouldSucceed)
    {
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
        var (svc, db, _, _) = CreateSut(now);
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, status: status, openAt: now.AddDays(openDays), dueAt: now.AddDays(dueDays));

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes("content"));
        if (shouldSucceed)
        {
            var res = await svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms, "ok.pdf", ms.Length, "exact due");
            res.VersionNo.Should().Be(1);
        }
        else
        {
            var act = () => svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms, "ok.pdf", ms.Length, "note");
            await act.Should().ThrowAsync<AppException>()
                .Where(e => e.StatusCode == 409 && e.MessageCode == Messages.SubClosedOrExpired);
        }
    }

    [Fact]
    public async System.Threading.Tasks.Task Submit_FirstWithoutFile_BadRequest()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db);

        var act = () => svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, null, null, null, "only note");
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 400 && e.MessageCode == Messages.SubFileRequiredFirst);
    }

    [Fact]
    public async System.Threading.Tasks.Task Submit_Resubmit_IncrementsVersion_ReplacesOrKeepsFile()
    {
        var (svc, db, storage, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db);

        // v1 with file
        using var ms1 = new MemoryStream(Encoding.UTF8.GetBytes("v1"));
        var r1 = await svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms1, "MyReport.pdf", ms1.Length, "first");
        r1.VersionNo.Should().Be(1);
        r1.FileName.Should().Be("MyReport.pdf");
        storage.Files.Should().HaveCount(1);
        var key1 = storage.Files.Keys.Single();
        key1.Should().NotContain("MyReport");

        // v2 note only -> keeps file & key
        var r2 = await svc.SubmitAsync(sc.Student2.UserId, sc.Assignment.AssignmentId, null, null, null, "note updated");
        r2.VersionNo.Should().Be(2);
        r2.FileName.Should().Be("MyReport.pdf");
        r2.TextNote.Should().Be("note updated");
        storage.Files.Should().ContainKey(key1);

        // v3 new file -> replaces old file
        using var ms3 = new MemoryStream(Encoding.UTF8.GetBytes("v3"));
        var r3 = await svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms3, "Final.docx", ms3.Length, "v3 note");
        r3.VersionNo.Should().Be(3);
        r3.FileName.Should().Be("Final.docx");
        storage.Files.Should().NotContainKey(key1);
        storage.Files.Should().HaveCount(1);
    }

    [Fact]
    public async System.Threading.Tasks.Task Submit_AlreadyGraded_Conflict()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1, finalScore: 9.0m);

        using var ms = new MemoryStream(Encoding.UTF8.GetBytes("late"));
        var act = () => svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms, "new.pdf", ms.Length, "edit");
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 409 && e.MessageCode == Messages.SubAlreadyGraded);
    }

    [Fact]
    public async System.Threading.Tasks.Task Submit_ZipWithExe_RollsBackStorage()
    {
        var (svc, db, storage, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db);

        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var e = zip.CreateEntry("bad.exe");
            using var sw = new StreamWriter(e.Open());
            sw.Write("exe");
        }
        ms.Position = 0;

        var act = () => svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms, "bad.zip", ms.Length, "note");
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 400 && e.MessageCode == Messages.SubZipContainsExe);
        storage.Files.Should().BeEmpty();
    }

    [Fact]
    public async System.Threading.Tasks.Task Individual_SubmitWithoutPriorDetail_TwoStudentsSeparate()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "INDIVIDUAL", status: "OPEN", linkGroupToAssignment: false);

        using var ms1 = new MemoryStream(Encoding.UTF8.GetBytes("s1"));
        var r1 = await svc.SubmitAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, ms1, "s1.pdf", ms1.Length, "n1");
        using var ms2 = new MemoryStream(Encoding.UTF8.GetBytes("s2"));
        var r2 = await svc.SubmitAsync(sc.Student2.UserId, sc.Assignment.AssignmentId, ms2, "s2.pdf", ms2.Length, "n2");

        r1.VersionNo.Should().Be(1);
        r2.VersionNo.Should().Be(1);
        r1.GroupId.Should().NotBe(r2.GroupId);
    }
}
