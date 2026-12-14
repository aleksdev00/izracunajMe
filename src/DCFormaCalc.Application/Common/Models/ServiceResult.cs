namespace DCFormaCalc.Application.Common.Models;

/// <summary>
/// Represents the outcome of an application operation without relying on exceptions for expected failures.
/// </summary>
public sealed class ServiceResult<T>
{
    private ServiceResult(bool succeeded, T? value, string? errorCode, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        Value = value;
        ErrorCode = errorCode;
        Errors = errors;
    }

    public bool Succeeded { get; }

    public T? Value { get; }

    public string? ErrorCode { get; }

    public IReadOnlyList<string> Errors { get; }

    public static ServiceResult<T> Success(T value) =>
        new(true, value, null, []);

    public static ServiceResult<T> Failure(string errorCode, params string[] errors) =>
        new(false, default, errorCode, errors);
}
