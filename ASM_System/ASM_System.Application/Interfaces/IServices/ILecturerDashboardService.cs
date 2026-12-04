using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Dashboard;

namespace ASM_System.Application.Interfaces.IServices;

public interface ILecturerDashboardService
{
    Task<ApiResponse<LecturerDashboardDto>> GetDashboardAsync(
        long lecturerId,
        long? semesterId,
        CancellationToken cancellationToken = default);
}
