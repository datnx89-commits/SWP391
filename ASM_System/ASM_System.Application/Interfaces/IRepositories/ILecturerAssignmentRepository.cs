using ASM_System.Domain.Entities;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface ILecturerAssignmentRepository
{
    System.Threading.Tasks.Task CloseExpiredOpenAssignmentsAsync(
        long lecturerId,
        CancellationToken cancellationToken = default);

    Task<(List<Assignment> Items, int TotalCount)> GetPagedLecturerAssignmentsAsync(
        long lecturerId,
        long? classId,
        string? status,
        DateTime? dueFrom,
        DateTime? dueTo,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Class?> GetClassWithSubjectAsync(long classId, CancellationToken cancellationToken = default);

    Task<List<AssignmentTemplate>> GetAvailableTemplatesForClassAsync(
        long classId,
        long subjectId,
        CancellationToken cancellationToken = default);

    Task<List<Assignment>> GetReusableGroupAssignmentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<List<User>> GetEnrolledActiveStudentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<Assignment?> GetAssignmentDetailByIdAsync(
        long assignmentId,
        CancellationToken cancellationToken = default);

    Task<AssignmentTemplate?> GetTemplateByIdAsync(
        long templateId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsAssignmentForClassTemplateAsync(
        long classId,
        long templateId,
        CancellationToken cancellationToken = default);

    Task<Assignment?> GetGroupAssignmentWithGroupsAsync(
        long assignmentId,
        CancellationToken cancellationToken = default);

    Task<List<string>> GetExistingGroupNamesInClassAsync(
        long classId,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task AddAssignmentAsync(
        Assignment assignment,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task AddGroupsAndLinksAsync(
        IEnumerable<Group> newGroups,
        IEnumerable<AssignmentGroup> assignmentGroups,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task UpdateAssignmentCoreAsync(
        long assignmentId,
        DateTime openAt,
        DateTime dueAt,
        string status,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task ReplaceGroupMembersAsync(
        Dictionary<long, List<long>> groupToStudentIds,
        long teacherId,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
