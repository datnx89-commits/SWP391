using ASM_System.Domain.Entities;
using Task = System.Threading.Tasks.Task;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface IAdminClassRepository
{
    Task<(List<(Class ClassEntity, int EnrolledCount)> Items, int TotalCount)> GetPagedAsync(
        string? keyword,
        long? subjectId,
        long? semesterId,
        long? lecturerId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<Class?> GetByIdAsync(
        long classId,
        bool trackChanges = false,
        CancellationToken cancellationToken = default);

    Task<(int EnrolledCount, int AssignmentCount, int GroupCount)> GetCountsAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<List<Setting>> GetSubjectsAsync(bool activeOnly = true, CancellationToken cancellationToken = default);

    Task<List<Setting>> GetSemestersAsync(bool activeOnly = true, CancellationToken cancellationToken = default);

    Task<List<User>> GetLecturersAsync(bool activeOnly = true, CancellationToken cancellationToken = default);

    Task<bool> IsValidSubjectAsync(long subjectId, bool requireActive = true, CancellationToken cancellationToken = default);

    Task<bool> IsValidSemesterAsync(long semesterId, bool requireActive = true, CancellationToken cancellationToken = default);

    Task<bool> IsValidLecturerAsync(long teacherId, bool requireActive = true, CancellationToken cancellationToken = default);

    Task<bool> ExistsByClassCodeAsync(
        string classCode,
        long? excludeClassId = null,
        CancellationToken cancellationToken = default);

    Task<HashSet<string>> GetExistingClassCodesAsync(CancellationToken cancellationToken = default);

    Task<Class> AddAsync(Class classEntity, CancellationToken cancellationToken = default);

    Task UpdateAsync(Class classEntity, CancellationToken cancellationToken = default);
}
