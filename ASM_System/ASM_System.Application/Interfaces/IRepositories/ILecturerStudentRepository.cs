using ASM_System.Domain.Entities;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface ILecturerStudentRepository
{
    Task<Class?> GetClassWithEnrollmentsAsync(long classId, CancellationToken cancellationToken = default);

    Task<(List<ClassEnrollment> Items, int TotalCount)> GetPagedLecturerStudentsAsync(
        long lecturerId,
        long? classId,
        string? keyword,
        string? enrollmentStatus,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<List<User>> GetAvailableStudentsForClassAsync(
        long classId,
        string? keyword,
        CancellationToken cancellationToken = default);

    Task<List<User>> GetActiveStudentsByIdsAsync(
        IEnumerable<long> studentIds,
        CancellationToken cancellationToken = default);

    Task<HashSet<long>> GetEnrolledStudentIdsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default);

    Task<List<Class>> GetClassesByLecturerAsync(
        long lecturerId,
        CancellationToken cancellationToken = default);

    Task<List<User>> GetAllActiveStudentsAsync(CancellationToken cancellationToken = default);

    Task<Dictionary<long, HashSet<long>>> GetEnrolledStudentIdsByClassIdsAsync(
        IEnumerable<long> classIds,
        CancellationToken cancellationToken = default);

    Task<ClassEnrollment?> GetClassEnrollmentDetailAsync(
        long classId,
        long studentId,
        CancellationToken cancellationToken = default);

    Task<bool> IsStudentEnrolledInClassAsync(
        long classId,
        long studentId,
        CancellationToken cancellationToken = default);

    Task<int> CountEnrolledStudentsInClassAsync(
        long classId,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task AddClassEnrollmentsAsync(
        IEnumerable<ClassEnrollment> enrollments,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task UpdateEnrollmentAsync(
        ClassEnrollment currentEnrollment,
        long targetClassId,
        string enrollmentStatus,
        CancellationToken cancellationToken = default);

    System.Threading.Tasks.Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
