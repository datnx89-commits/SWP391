using System.Net;
using System.Net.Http.Json;
using System.Text;
using ASM_System.Application.Common;
using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer;
using ASM_System.Application.DTOs.Student;
using FluentAssertions;

namespace ASM_System.Tests.Api;

[Collection("SqlServerDb")]
public class LecturerSubmissionsControllerTests(TestDbFixture fixture)
{
    [Fact]
    public async Task List_Download_Grade_200_ThenStudentResultShowsScore()
    {
        await using var factory = new ApiFactory(fixture);
        await using var db = fixture.CreateDbContext();

        var fileBytes = Encoding.UTF8.GetBytes("submitted zip bytes");
        var key = await factory.Storage.SaveAsync(new MemoryStream(fileBytes), ".pdf");
        var sc = await SeedBuilder.CreateScenarioAsync(db, submissionVersionNo: 1, fileStorageKey: key, originalFileName: "TeamReport.pdf");

        // Student forbidden on lecturer endpoint
        var studentClient = factory.CreateClientAs(sc.Student1.UserId, "STUDENT");
        var studForbidden = await studentClient.GetAsync("/api/v1/lecturer/submissions");
        studForbidden.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Lecturer lists & downloads
        var lectClient = factory.CreateClientAs(sc.Lecturer.UserId, "LECTURER");
        var listRes = await lectClient.GetAsync($"/api/v1/lecturer/submissions?classId={sc.Class.ClassId}");
        listRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var dlRes = await lectClient.GetAsync($"/api/v1/lecturer/submissions/{sc.Assignment.AssignmentId}/{sc.Group.GroupId}/file");
        dlRes.StatusCode.Should().Be(HttpStatusCode.OK);
        (await dlRes.Content.ReadAsByteArrayAsync()).Should().Equal(fileBytes);

        // Grade 8.5 -> 200 OK MSG-GRADE-03
        var gradeRes = await lectClient.PutAsJsonAsync(
            $"/api/v1/lecturer/submissions/{sc.Assignment.AssignmentId}/{sc.Group.GroupId}/grade",
            new GradeSubmissionRequestDto(8.5m, "Great work!"));
        gradeRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var gradeBody = await gradeRes.Content.ReadFromJsonAsync<ApiResponse<LecturerSubmissionDetailDto>>();
        gradeBody!.MessageCode.Should().Be(Messages.GradeSaved);
        gradeBody.Data!.FinalScore.Should().Be(8.5m);

        // Student sees grade in result endpoint
        var studResultRes = await studentClient.GetAsync($"/api/v1/student/submissions/{sc.Assignment.AssignmentId}");
        studResultRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var studResult = await studResultRes.Content.ReadFromJsonAsync<ApiResponse<StudentSubmissionResultDto>>();
        studResult!.Data!.FinalScore.Should().Be(8.5m);
        studResult.Data.GraderName.Should().Be(sc.Lecturer.FullName);
        studResult.Data.Feedback.Should().Be("Great work!");
    }
}
