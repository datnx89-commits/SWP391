using ASM_System.Application.DTOs.Lecturer.Classes;
using ASM_System.Web.Models.Lecturer;

namespace ASM_System.Web.Services.Interfaces;

public interface ILecturerPageService
{
    Task<LecturerDashboardViewModel> BuildDashboardViewModelAsync(
        long? semesterId,
        CancellationToken cancellationToken = default);

    Task<LecturerClassListViewModel> BuildClassListViewModelAsync(
        LecturerClassFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<LecturerClassDetailViewModel> BuildClassDetailViewModelAsync(
        long classId,
        CancellationToken cancellationToken = default);
}
