using ASM_System.Domain.Entities;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface ILecturerGroupRepository
{
    Task<Class?> GetClassByIdAsync(long classId, CancellationToken cancellationToken = default);

    Task<(List<Group> Items, int TotalCount)> GetPagedLecturerGroupsAsync(
        long lecturerId,
        long? classId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Group?> GetGroupDetailByIdAsync(long groupId, CancellationToken cancellationToken = default);

    Task<List<User>> GetEnrolledNonDroppedStudentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<List<Assignment>> GetGroupAssignmentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsGroupNameInClassAsync(
        long classId,
        string groupName,
        long? excludeGroupId = null,
        CancellationToken cancellationToken = default);

    Task<Assignment?> GetAssignmentByIdAsync(long assignmentId, CancellationToken cancellationToken = default);

    Task<long> CreateGroupAsync(
        Group group,
        IEnumerable<GroupMember> members,
        AssignmentGroup? assignmentLink,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task UpdateGroupAsync(
        long groupId,
        string groupName,
        long? assignmentId,
        List<long>? newStudentIds,
        long teacherId,
        CancellationToken cancellationToken = default);
}
