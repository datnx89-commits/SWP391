using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Student;
using ASM_System.Infrastructure.DbContext;
using ASM_System.Infrastructure.Implement.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Tests.Services;

[Collection("SqlServerDb")]
public class PeerVoteServiceTests(TestDbFixture fixture)
{
    private (PeerVoteService Svc, AppDbContext Db, FakeClock Clock) CreateSut()
    {
        var db = fixture.CreateDbContext();
        var clock = new FakeClock(new DateTime(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc));
        return (new PeerVoteService(db, clock), db, clock);
    }

    [Fact]
    public async System.Threading.Tasks.Task List_UnsubmittedOrIndividual_Empty()
    {
        var (svc, db, _) = CreateSut();
        await using var _ = db;

        var unsub = await SeedBuilder.CreateScenarioAsync(db, submissionType: "GROUP", submissionVersionNo: 0);
        var indiv = await SeedBuilder.CreateScenarioAsync(db, submissionType: "INDIVIDUAL", submissionVersionNo: 1);

        var r1 = await svc.ListForStudentAsync(unsub.Student1.UserId, unsub.Class.ClassId, unsub.Assignment.AssignmentId, "ALL");
        r1.Data!.Items.Should().BeEmpty();
        r1.MessageCode.Should().Be(Messages.PeerListEmpty);

        var r2 = await svc.ListForStudentAsync(indiv.Student1.UserId, indiv.Class.ClassId, indiv.Assignment.AssignmentId, "ALL");
        r2.Data!.Items.Should().BeEmpty();
    }

    [Fact]
    public async System.Threading.Tasks.Task List_ShowsOtherMembersOnly_FilterPendingCompleted_AndUpsert()
    {
        var (svc, db, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "GROUP", status: "CLOSED", submissionVersionNo: 1);

        // Group has 3 members -> Student1 sees 2 targets (Student2, Student3), never self
        var initial = await svc.ListForStudentAsync(sc.Student1.UserId, sc.Class.ClassId, sc.Assignment.AssignmentId, "PENDING");
        initial.Data!.Items.Should().HaveCount(2);
        initial.Data.Items.Select(x => x.TargetStudentId).Should().BeEquivalentTo([sc.Student2.UserId, sc.Student3.UserId]);

        // Vote Student2 on CLOSED assignment (BR-PEER-07)
        var v1 = await svc.UpsertAsync(sc.Student1.UserId, new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student2.UserId, 4, "  Good job  "));
        v1.Stars.Should().Be(4);
        v1.Comment.Should().Be("Good job");

        // Vote Student2 again -> updates single row (BR-PEER-06)
        var v2 = await svc.UpsertAsync(sc.Student1.UserId, new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student2.UserId, 5, "Updated"));
        v2.VoteId.Should().Be(v1.VoteId);
        v2.Stars.Should().Be(5);
        (await db.Votes.CountAsync(v => v.AssignmentId == sc.Assignment.AssignmentId && v.StudentId == sc.Student1.UserId && v.TargetStudentId == sc.Student2.UserId)).Should().Be(1);

        var pending = await svc.ListForStudentAsync(sc.Student1.UserId, sc.Class.ClassId, sc.Assignment.AssignmentId, "PENDING");
        pending.Data!.Items.Should().ContainSingle(x => x.TargetStudentId == sc.Student3.UserId);

        var completed = await svc.ListForStudentAsync(sc.Student1.UserId, sc.Class.ClassId, sc.Assignment.AssignmentId, "COMPLETED");
        completed.Data!.Items.Should().ContainSingle(x => x.TargetStudentId == sc.Student2.UserId && x.CurrentStars == 5);
    }

    [Fact]
    public async System.Threading.Tasks.Task Vote_Self_InvalidStars_CommentTooLong_BadRequest()
    {
        var (svc, db, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "GROUP", submissionVersionNo: 1);

        // Self vote
        var actSelf = () => svc.UpsertAsync(sc.Student1.UserId, new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student1.UserId, 5, ""));
        await actSelf.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 400 && e.MessageCode == Messages.PeerInvalidInput);

        // Stars out of 1..5
        foreach (var badStars in new[] { 0, 6 })
        {
            var actStars = () => svc.UpsertAsync(sc.Student1.UserId, new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student2.UserId, badStars, ""));
            await actStars.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 400 && e.MessageCode == Messages.PeerInvalidInput);
        }

        // Comment > 500
        var actComment = () => svc.UpsertAsync(sc.Student1.UserId, new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student2.UserId, 4, new string('a', 501)));
        await actComment.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 400 && e.MessageCode == Messages.PeerCommentTooLong);
    }

    [Fact]
    public async System.Threading.Tasks.Task Vote_Draft_Dropped_OrNotSameGroup_Conflict()
    {
        var (svc, db, _) = CreateSut();
        await using var _ = db;

        var draft = await SeedBuilder.CreateScenarioAsync(db, status: "DRAFT", submissionVersionNo: 1);
        var actDraft = () => svc.UpsertAsync(draft.Student1.UserId, new SavePeerVoteRequestDto(draft.Assignment.AssignmentId, draft.Group.GroupId, draft.Student2.UserId, 4, ""));
        await actDraft.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 409 && e.MessageCode == Messages.PeerCannotEvaluate);

        var open = await SeedBuilder.CreateScenarioAsync(db, status: "OPEN", submissionVersionNo: 1);
        var actDropped = () => svc.UpsertAsync(open.DroppedStudent.UserId, new SavePeerVoteRequestDto(open.Assignment.AssignmentId, open.Group.GroupId, open.Student1.UserId, 4, ""));
        await actDropped.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 409 && e.MessageCode == Messages.PeerCannotEvaluate);

        var actOutside = () => svc.UpsertAsync(open.Student1.UserId, new SavePeerVoteRequestDto(open.Assignment.AssignmentId, open.Group.GroupId, open.DroppedStudent.UserId, 4, ""));
        await actOutside.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 409 && e.MessageCode == Messages.PeerCannotEvaluate);
    }

    [Fact]
    public async System.Threading.Tasks.Task Aggregate_AndLecturerReport_ExpectedAndAverage()
    {
        var (svc, db, _) = CreateSut();
        await using var _ = db;
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "GROUP", submissionVersionNo: 1);

        // Student1 and Student3 vote for Student2 (4 and 5 stars)
        await svc.UpsertAsync(sc.Student1.UserId, new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student2.UserId, 4, "On time"));
        await svc.UpsertAsync(sc.Student3.UserId, new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student2.UserId, 5, "Helpful"));

        var aggS2 = await svc.AggregateForStudentAsync(sc.Student2.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId);
        aggS2.AverageStars.Should().Be(4.5);
        aggS2.ReceivedVotes.Should().Be(2);
        aggS2.ExpectedVotes.Should().Be(2); // 3 members - 1
        aggS2.Comments.Should().BeEquivalentTo(["On time", "Helpful"]);

        var aggS1 = await svc.AggregateForStudentAsync(sc.Student1.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId);
        aggS1.AverageStars.Should().BeNull();
        aggS1.ReceivedVotes.Should().Be(0);
        aggS1.ExpectedVotes.Should().Be(2);

        var report = await svc.ReportForLecturerAsync(sc.Lecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId);
        report.MemberCount.Should().Be(3);
        report.ExpectedVotes.Should().Be(6); // 3 * (3 - 1)
        report.ReceivedVotes.Should().Be(2);
        report.Items.Should().HaveCount(3);
        report.Items.Single(x => x.StudentId == sc.Student2.UserId).AverageStars.Should().Be(4.5);

        // Other lecturer forbidden
        var actOther = () => svc.ReportForLecturerAsync(sc.OtherLecturer.UserId, sc.Assignment.AssignmentId, sc.Group.GroupId);
        await actOther.Should().ThrowAsync<AppException>().Where(e => e.StatusCode == 403 && e.MessageCode == Messages.AuthForbidden);
    }
}
