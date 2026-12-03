using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Lecturer;
using ASM_System.Infrastructure.DbContext;
using ASM_System.Infrastructure.Implement.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;

namespace ASM_System.Tests.Services;

[Collection("SqlServerDb")]
public class GradingServiceTests(TestDbFixture fixture)
{
    private (SubmissionService Svc, AppDbContext Db, FakeFileStorage Storage, FakeClock Clock) CreateSut(DateTime? nowUtc = null)
    {
        var db = fixture.CreateDbContext();
        var storage = new FakeFileStorage();
        var clock = new FakeClock(nowUtc ?? new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc));
        var config = new ConfigurationBuilder().Build();
        var peer = new PeerVoteService(db, clock);
        return (new SubmissionService(db, storage, clock, peer, config), db, storage, clock);
    }

    [Fact]
    public async System.Threading.Tasks.Task List_OnlyOwnClasses_IncludesNotSubmitted_AndFilters()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;

        var scNotSub = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 0);
        var scPending = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1);
        var scGraded = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1, finalScore: 8.5m);

        // Not submitted
        var rNotSub = await svc.ListForLecturerAsync(scNotSub.Lecturer.UserId, scNotSub.Class.ClassId, null, "NOT_SUBMITTED", null);
        rNotSub.Data!.Items.Should().ContainSingle(x => x.GroupId == scNotSub.Group.GroupId && x.GradeStatus == "NOT_SUBMITTED");

        // Pending
        var rPending = await svc.ListForLecturerAsync(scPending.Lecturer.UserId, scPending.Class.ClassId, null, "PENDING", null);
        rPending.Data!.Items.Should().ContainSingle(x => x.GroupId == scPending.Group.GroupId && x.GradeStatus == "PENDING");

        // Graded
        var rGraded = await svc.ListForLecturerAsync(scGraded.Lecturer.UserId, scGraded.Class.ClassId, null, "GRADED", null);
        rGraded.Data!.Items.Should().ContainSingle(x => x.GroupId == scGraded.Group.GroupId && x.GradeStatus == "GRADED" && x.FinalScore == 8.5m);

        // Other lecturer querying class -> 403 MSG-AUTH-02
        var actOther = () => svc.ListForLecturerAsync(scGraded.OtherLecturer.UserId, scGraded.Class.ClassId, null, "ALL", null);
        await actOther.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 403 && e.MessageCode == Messages.AuthForbidden);
    }

    [Fact]
    public async System.Threading.Tasks.Task Stats_MatchFilter_AndAverageScore()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;

        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1, finalScore: 8.0m);

        var stats = await svc.StatsForLecturerAsync(sc.Lecturer.UserId, sc.Class.ClassId, sc.Assignment.AssignmentId);
        stats.Total.Should().Be(1);
        stats.Submitted.Should().Be(1);
        stats.Graded.Should().Be(1);
        stats.Pending.Should().Be(0);
        stats.NotSubmitted.Should().Be(0);
        stats.AverageScore.Should().Be(8.00m);
    }

    [Fact]
    public async System.Threading.Tasks.Task GetAndGrade_OtherLecturer_Forbidden_UnknownPair_NotFound()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1);

        var actGetOther = () => svc.GetForLecturerAsync(sc.OtherLecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId);
        await actGetOther.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 403 && e.MessageCode == Messages.AuthForbidden);

        var actGradeOther = () => svc.GradeAsync(sc.OtherLecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId, new GradeSubmissionRequestDto(8.0m, "ok"));
        await actGradeOther.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 403 && e.MessageCode == Messages.AuthForbidden);

        var actUnknown = () => svc.GetForLecturerAsync(sc.Lecturer.UserId, 999999, 999999);
        await actUnknown.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 404 && e.MessageCode == Messages.LectSubNotFound);
    }

    [Fact]
    public async System.Threading.Tasks.Task Grade_NotSubmitted_Conflict()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 0);

        var act = () => svc.GradeAsync(sc.Lecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId, new GradeSubmissionRequestDto(7.5m, "no file"));
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 409 && e.MessageCode == Messages.GradeNotSubmitted);
    }

    [Theory]
    [InlineData(-0.01, Messages.GradeScoreOutOfRange)]
    [InlineData(10.01, Messages.GradeScoreOutOfRange)]
    [InlineData(8.123, Messages.GradeScoreOutOfRange)]
    public async System.Threading.Tasks.Task Grade_OutOfRange_BadRequest(decimal invalidScore, string expectedCode)
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1);

        var act = () => svc.GradeAsync(sc.Lecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId, new GradeSubmissionRequestDto(invalidScore, "bad"));
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 400 && e.MessageCode == expectedCode);
    }

    [Fact]
    public async System.Threading.Tasks.Task Grade_NullScore_BadRequest()
    {
        var (svc, db, _, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1);

        var act = () => svc.GradeAsync(sc.Lecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId, new GradeSubmissionRequestDto(null, "missing"));
        await act.Should().ThrowAsync<AppException>()
            .Where(e => e.StatusCode == 400 && e.MessageCode == Messages.GradeScoreRequired);
    }

    [Fact]
    public async System.Threading.Tasks.Task Grade_AndRegrade_UpdatesScoreGraderAndTime()
    {
        var t1 = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc);
        var (svc, db, _, clock) = CreateSut(t1);
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1);

        var g1 = await svc.GradeAsync(sc.Lecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId, new GradeSubmissionRequestDto(0m, "Initial"));
        g1.FinalScore.Should().Be(0m);
        g1.GradedByName.Should().Be(sc.Lecturer.FullName);
        g1.GradedAt.Should().Be(t1);

        var t2 = t1.AddHours(2);
        clock.UtcNow = t2;
        var g2 = await svc.GradeAsync(sc.Lecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId, new GradeSubmissionRequestDto(10m, "Updated"));
        g2.FinalScore.Should().Be(10m);
        g2.FinalFeedback.Should().Be("Updated");
        g2.GradedAt.Should().Be(t2);
    }
}
