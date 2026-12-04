using ASM_System.Domain.Entities;

namespace ASM_System.Application.Interfaces.IRepositories;

public interface ILecturerClassRepository
{
    Task<string?> GetLecturerFullNameAsync(long lecturerId, CancellationToken cancellationToken = default);
    Task<List<Setting>> GetActiveSemestersAsync(CancellationToken cancellationToken = default);
    Task<bool> IsValidSemesterAsync(long semesterId, CancellationToken cancellationToken = default);
    Task<List<Class>> GetLecturerClassesWithEnrollmentsAsync(
        long lecturerId,
        long? semesterId,
        CancellationToken cancellationToken = default);
    Task<(List<Class> Items, int TotalCount)> GetPagedLecturerClassesAsync(
        long lecturerId,
        string? keyword,
        long? semesterId,
        string? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<Class?> GetClassDetailByIdAsync(long classId, CancellationToken cancellationToken = default);
}
