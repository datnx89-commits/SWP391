using FluentAssertions;

namespace ASM_System.Tests.Api;

[Collection("SqlServerDb")]
public class ApiContractTests(TestDbFixture fixture)
{
    [Fact]
    public async Task NoResponseContainsFileStorageKey()
    {
        await using var factory = new ApiFactory(fixture);
        await using var db = fixture.CreateDbContext();
        const string secretKey = "secret_internal_storage_key_999.pdf";
        var sc = await SeedBuilder.CreateScenarioAsync(
            db,
            submissionVersionNo: 1,
            fileStorageKey: secretKey,
            originalFileName: "PublicName.pdf",
            finalScore: 9.0m);

        var studClient = factory.CreateClientAs(sc.Student1.UserId, "STUDENT");
        var lectClient = factory.CreateClientAs(sc.Lecturer.UserId, "LECTURER");

        var responses = new[]
        {
            await studClient.GetAsync($"/api/v1/student/assignments/{sc.Assignment.AssignmentId}"),
            await studClient.GetAsync($"/api/v1/student/submissions?classId={sc.Class.ClassId}"),
            await studClient.GetAsync($"/api/v1/student/submissions/{sc.Assignment.AssignmentId}"),
            await lectClient.GetAsync($"/api/v1/lecturer/submissions?classId={sc.Class.ClassId}"),
            await lectClient.GetAsync($"/api/v1/lecturer/submissions/{sc.Assignment.AssignmentId}/{sc.Group.GroupId}")
        };

        foreach (var resp in responses)
        {
            resp.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);
            var json = await resp.Content.ReadAsStringAsync();
            json.Should().NotContain(secretKey);
            json.Should().NotContainEquivalentOf("fileStorageKey");
        }
    }
}
