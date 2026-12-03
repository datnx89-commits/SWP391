using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Student;
using FluentAssertions;

namespace ASM_System.Tests.Api;

[Collection("SqlServerDb")]
public class StudentAssignmentsControllerTests(TestDbFixture fixture)
{
    [Fact]
    public async Task List_AsStudent_200_AndAsLecturer_403()
    {
        await using var factory = new ApiFactory(fixture);
        await using var db = fixture.CreateDbContext();
        var sc = await SeedBuilder.CreateScenarioAsync(db);

        var studentClient = factory.CreateClientAs(sc.Student1.UserId, "STUDENT");
        var res = await studentClient.GetAsync($"/api/v1/student/assignments?classId={sc.Class.ClassId}");
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await res.Content.ReadFromJsonAsync<ApiResponse<PagedResult<StudentAssignmentListItemDto>>>();
        body!.Success.Should().BeTrue();
        body.MessageCode.Should().Be(Messages.SubOk);
        body.Data!.Items.Should().ContainSingle(x => x.AssignmentId == sc.Assignment.AssignmentId);

        var lecturerClient = factory.CreateClientAs(sc.Lecturer.UserId, "LECTURER");
        var forbidden = await lecturerClient.GetAsync("/api/v1/student/assignments");
        forbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var err = await forbidden.Content.ReadFromJsonAsync<ApiResponse<object?>>();
        err!.MessageCode.Should().Be(Messages.AuthForbidden);
    }

    [Fact]
    public async Task Submit_Multipart_201_ThenDetailAndDownload()
    {
        await using var factory = new ApiFactory(fixture);
        await using var db = fixture.CreateDbContext();
        var sc = await SeedBuilder.CreateScenarioAsync(db);

        var client = factory.CreateClientAs(sc.Student1.UserId, "STUDENT");
        using var form = new MultipartFormDataContent();
        var fileBytes = Encoding.UTF8.GetBytes("hello submission pdf");
        var fileContent = new ByteArrayContent(fileBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        form.Add(fileContent, "file", "Iteration1.pdf");
        form.Add(new StringContent("First upload"), "textNote");

        var postRes = await client.PostAsync($"/api/v1/student/assignments/{sc.Assignment.AssignmentId}/submission", form);
        postRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var submitBody = await postRes.Content.ReadFromJsonAsync<ApiResponse<SubmitAssignmentResultDto>>();
        submitBody!.MessageCode.Should().Be(Messages.SubSubmitted);
        submitBody.Data!.VersionNo.Should().Be(1);
        submitBody.Data.FileName.Should().Be("Iteration1.pdf");

        var detailRes = await client.GetAsync($"/api/v1/student/assignments/{sc.Assignment.AssignmentId}");
        detailRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var detailBody = await detailRes.Content.ReadFromJsonAsync<ApiResponse<StudentAssignmentDetailDto>>();
        detailBody!.Data!.Submission!.VersionNo.Should().Be(1);
        detailBody.Data.Group!.Members.Should().HaveCount(3);

        var dlRes = await client.GetAsync($"/api/v1/student/assignments/{sc.Assignment.AssignmentId}/submission/file");
        dlRes.StatusCode.Should().Be(HttpStatusCode.OK);
        dlRes.Content.Headers.ContentDisposition!.FileNameStar.Should().Be("Iteration1.pdf");
        (await dlRes.Content.ReadAsByteArrayAsync()).Should().Equal(fileBytes);

        // Dropped student cannot download
        var droppedClient = factory.CreateClientAs(sc.DroppedStudent.UserId, "STUDENT");
        var dlDenied = await droppedClient.GetAsync($"/api/v1/student/assignments/{sc.Assignment.AssignmentId}/submission/file");
        dlDenied.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
