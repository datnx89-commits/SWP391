namespace ASM_System.Application.DTOs.Common;

public record Result<T>(T? Value, string? Error = null)
{
    public bool Success => Error is null;
    public static Result<T> Ok(T value) => new(value);
    public static Result<T> Fail(string error) => new(default, error);
}
