using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Application.DTOs.Lecturer.Dashboard;

namespace ASM_System.Application.Interfaces.IServices;

public interface ILecturerClassService
{
    Task<ApiResponse<PagedResult<LecturerClassListItemDto>>> GetClassesAsync(
        long lecturerId,
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerClassDetailDto>> GetClassDetailAsync(
        long lecturerId,
        long classId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<List<SemesterOptionDto>>> GetActiveSemestersAsync(
        CancellationToken cancellationToken = default);
}
