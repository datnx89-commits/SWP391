using ASM_System.Application.Interfaces.IRepositories;

namespace ASM_System.Infrastructure.Implement.Services;

internal static class LecturerInputValidator
{
    public const int MaxKeywordLength = 100;
    public const int MaxPageNumber = 10000;
    public const int MaxPageSize = 50;

    public static async Task<string?> ValidateSemesterAsync(
        ILecturerClassRepository repository,
        long? semesterId,
        CancellationToken cancellationToken)
    {
        if (!semesterId.HasValue)
        {
            return null;
        }

        if (semesterId.Value <= 0)
        {
            return "SemesterId must be greater than 0.";
        }

        var isValid = await repository.IsValidSemesterAsync(semesterId.Value, cancellationToken);
        return isValid ? null : "Selected semester does not exist or is inactive.";
    }
}
