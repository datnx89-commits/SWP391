using ASM_System.Application.DTOs.Common;
using ASM_System.Application.DTOs.Lecturer.Students;

namespace ASM_System.Application.Interfaces.IServices;

public interface ILecturerStudentService
{
    Task<ApiResponse<PagedResult<LecturerStudentListItemDto>>> GetStudentsAsync(
        long lecturerId,
        LecturerStudentFilterDto filter,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AvailableStudentsResponseDto>> GetAvailableStudentsAsync(
        long lecturerId,
        long classId,
        string? keyword,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<AddStudentsToClassResultDto>> AddStudentsToClassAsync(
        long lecturerId,
        long classId,
        AddStudentsToClassRequestDto request,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<StudentImportResultDto>> ImportStudentsAsync(
        long lecturerId,
        string fileName,
        Stream fileStream,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerStudentDetailDto>> GetStudentDetailAsync(
        long lecturerId,
        long classId,
        long studentId,
        CancellationToken cancellationToken = default);

    Task<ApiResponse<LecturerStudentDetailDto>> UpdateStudentEnrollmentAsync(
        long lecturerId,
        long classId,
        long studentId,
        UpdateStudentEnrollmentRequestDto request,
        CancellationToken cancellationToken = default);
}
