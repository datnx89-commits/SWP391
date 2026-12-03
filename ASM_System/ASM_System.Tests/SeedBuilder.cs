using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;

namespace ASM_System.Tests;

public record SeededScenario(
    User Lecturer,
    User OtherLecturer,
    Class Class,
    User Student1,
    User Student2,
    User Student3,
    User DroppedStudent,
    Group Group,
    AssignmentTemplate Template,
    Assignment Assignment,
    AssignmentGroup? AssignmentGroup);

public static class SeedBuilder
{
    private static int _counter;

    public static async Task<SeededScenario> CreateScenarioAsync(
        AppDbContext db,
        string submissionType = "GROUP",
        string status = "OPEN",
        DateTime? openAt = null,
        DateTime? dueAt = null,
        bool linkGroupToAssignment = true,
        int submissionVersionNo = 0,
        string? fileStorageKey = null,
        string? originalFileName = null,
        decimal? finalScore = null)
    {
        var tag = $"{Interlocked.Increment(ref _counter)}{Guid.NewGuid():N}"[..8];
        var now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

        var lecturer = NewUser($"lec{tag}", "ACTIVE");
        var otherLecturer = NewUser($"olec{tag}", "ACTIVE");
        var s1 = NewUser($"st1{tag}", "ACTIVE");
        var s2 = NewUser($"st2{tag}", "ACTIVE");
        var s3 = NewUser($"st3{tag}", "ACTIVE");
        var dropped = NewUser($"drp{tag}", "ACTIVE");

        db.Users.AddRange(lecturer, otherLecturer, s1, s2, s3, dropped);
        await db.SaveChangesAsync();

        // Roles from seed Settings: 3 = ROLE_LECTURER, 4 = ROLE_STUDENT; Subject = 5, Semester = 6
        db.UserRoles.AddRange(
            new UserRole { UserId = lecturer.UserId, RoleId = 3 },
            new UserRole { UserId = otherLecturer.UserId, RoleId = 3 },
            new UserRole { UserId = s1.UserId, RoleId = 4 },
            new UserRole { UserId = s2.UserId, RoleId = 4 },
            new UserRole { UserId = s3.UserId, RoleId = 4 },
            new UserRole { UserId = dropped.UserId, RoleId = 4 });

        var cls = new Class
        {
            ClassCode = $"TST-{tag}",
            SubjectId = 5,
            SemesterId = 6,
            TeacherId = lecturer.UserId,
            MaxStudents = 30,
            Status = "ACTIVE"
        };
        db.Classes.Add(cls);
        await db.SaveChangesAsync();

        db.ClassEnrollments.AddRange(
            new ClassEnrollment { ClassId = cls.ClassId, StudentId = s1.UserId, EnrollmentStatus = "ENROLLED" },
            new ClassEnrollment { ClassId = cls.ClassId, StudentId = s2.UserId, EnrollmentStatus = "ENROLLED" },
            new ClassEnrollment { ClassId = cls.ClassId, StudentId = s3.UserId, EnrollmentStatus = "ENROLLED" },
            new ClassEnrollment { ClassId = cls.ClassId, StudentId = dropped.UserId, EnrollmentStatus = "DROPPED" });

        var group = new Group
        {
            ClassId = cls.ClassId,
            GroupName = $"Group-{tag}",
            CreatedByTeacherId = lecturer.UserId
        };
        db.Groups.Add(group);
        await db.SaveChangesAsync();

        db.GroupMembers.AddRange(
            new GroupMember { GroupId = group.GroupId, StudentId = s1.UserId, AddedByTeacherId = lecturer.UserId },
            new GroupMember { GroupId = group.GroupId, StudentId = s2.UserId, AddedByTeacherId = lecturer.UserId },
            new GroupMember { GroupId = group.GroupId, StudentId = s3.UserId, AddedByTeacherId = lecturer.UserId });

        var template = new AssignmentTemplate
        {
            SubjectId = 5,
            CreatedBySubjectManagerId = 2,
            Title = $"Assignment {tag}",
            Description = "Test assignment description.",
            Weight = 30.00m,
            SubmissionType = submissionType
        };
        db.AssignmentTemplates.Add(template);
        await db.SaveChangesAsync();

        var assignment = new Assignment
        {
            ClassId = cls.ClassId,
            TemplateId = template.TemplateId,
            PublishedByTeacherId = lecturer.UserId,
            OpenAt = openAt ?? now.AddDays(-5),
            DueAt = dueAt ?? now.AddDays(5),
            Status = status
        };
        db.Assignments.Add(assignment);
        await db.SaveChangesAsync();

        AssignmentGroup? ag = null;
        if (linkGroupToAssignment)
        {
            ag = new AssignmentGroup
            {
                AssignmentId = assignment.AssignmentId,
                GroupId = group.GroupId,
                SubmissionVersionNo = submissionVersionNo,
                FileStorageKey = submissionVersionNo > 0 ? (fileStorageKey ?? $"seed_{tag}.pdf") : null,
                OriginalFileName = submissionVersionNo > 0 ? (originalFileName ?? "seed.pdf") : null,
                TextNote = submissionVersionNo > 0 ? "Seed note" : "",
                SubmittedAt = submissionVersionNo > 0 ? now.AddHours(-1) : null,
                FinalScore = finalScore,
                FinalFeedback = finalScore.HasValue ? "Seed feedback" : "",
                GradedByTeacherId = finalScore.HasValue ? lecturer.UserId : null,
                GradedAt = finalScore.HasValue ? now : null
            };
            db.AssignmentGroups.Add(ag);
        }

        await db.SaveChangesAsync();
        return new SeededScenario(lecturer, otherLecturer, cls, s1, s2, s3, dropped, group, template, assignment, ag);
    }

    private static User NewUser(string username, string status) =>
        new()
        {
            Username = username,
            Email = $"{username}@ams.test",
            PasswordHash = "$2a$12$placeholderplaceholderplaceholderplaceholderplaceholder",
            FullName = $"User {username}",
            AccountStatus = status,
            EmailVerifiedAt = DateTime.UtcNow
        };
}
