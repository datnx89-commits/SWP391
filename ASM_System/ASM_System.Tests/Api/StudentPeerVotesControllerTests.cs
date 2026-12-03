using System.Net;
using System.Net.Http.Json;
using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer;
using ASM_System.Application.DTOs.Student;
using FluentAssertions;

namespace ASM_System.Tests.Api;

[Collection("SqlServerDb")]
public class StudentPeerVotesControllerTests(TestDbFixture fixture)
{
    [Fact]
    public async Task Vote_Put_200_MSG_PEER_01_ThenListAndLecturerReport()
    {
        await using var factory = new ApiFactory(fixture);
        await using var db = fixture.CreateDbContext();
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionType: "GROUP", submissionVersionNo: 1);

        var s1Client = factory.CreateClientAs(sc.Student1.UserId, "STUDENT");

        var optRes = await s1Client.GetAsync($"/api/v1/student/peer-votes/assignment-options?classId={sc.Class.ClassId}");
        optRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var opts = await optRes.Content.ReadFromJsonAsync<ApiResponse<List<StudentAssignmentOptionDto>>>();
        opts!.Data.Should().ContainSingle(x => x.AssignmentId == sc.Assignment.AssignmentId);

        var putRes = await s1Client.PutAsJsonAsync(
            "/api/v1/student/peer-votes",
            new SavePeerVoteRequestDto(sc.Assignment.AssignmentId, sc.Group.GroupId, sc.Student2.UserId, 5, "Awesome"));
        putRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var saved = await putRes.Content.ReadFromJsonAsync<ApiResponse<SavedPeerVoteDto>>();
        saved!.MessageCode.Should().Be(Messages.PeerSaved);
        saved.Data!.Stars.Should().Be(5);

        var listRes = await s1Client.GetAsync($"/api/v1/student/peer-votes?assignmentId={sc.Assignment.AssignmentId}&status=COMPLETED");
        listRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await listRes.Content.ReadFromJsonAsync<ApiResponse<PagedResult<PeerEvaluationItemDto>>>();
        list!.Data!.Items.Should().ContainSingle(x => x.TargetStudentId == sc.Student2.UserId && x.CurrentStars == 5);

        var lectClient = factory.CreateClientAs(sc.Lecturer.UserId, "LECTURER");
        var reportRes = await lectClient.GetAsync($"/api/v1/lecturer/submissions/{sc.Assignment.AssignmentId}/{sc.Group.GroupId}/peer-evaluations");
        reportRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var report = await reportRes.Content.ReadFromJsonAsync<ApiResponse<PeerEvaluationReportDto>>();
        report!.Data!.ReceivedVotes.Should().Be(1);
    }
}
