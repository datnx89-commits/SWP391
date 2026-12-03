using ASM_System.Domain.Entities;
using ASM_System.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;

namespace ASM_System.Infrastructure.Implement.Services;

public static class AssignmentAccess
{
    public static IQueryable<Assignment> ForStudent(AppDbContext db, long studentId) =>
        from a in db.Assignments
        join ce in db.ClassEnrollments on a.ClassId equals ce.ClassId
        where ce.StudentId == studentId
              && ce.EnrollmentStatus != "DROPPED"
              && a.Status != "DRAFT"
        select a;

    public static IQueryable<Assignment> ForLecturer(AppDbContext db, long lecturerId) =>
        db.Assignments.Where(a => a.Class.TeacherId == lecturerId);

    public static Task<long?> StudentGroupForAsync(
        AppDbContext db,
        long studentId,
        long assignmentId,
        CancellationToken ct = default) =>
        (from ag in db.AssignmentGroups
         join gm in db.GroupMembers on ag.GroupId equals gm.GroupId
         where ag.AssignmentId == assignmentId && gm.StudentId == studentId
         select (long?)ag.GroupId)
        .FirstOrDefaultAsync(ct);
}
