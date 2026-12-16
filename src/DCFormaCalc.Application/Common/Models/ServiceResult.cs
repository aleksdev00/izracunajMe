namespace DCFormaCalc.Application.Common.Models;

/// <summary>
/// Represents the outcome of an application operation without relying on exceptions for expected failures.
/// </summary>
public abstract class ServiceResult
{
    protected ServiceResult(bool succeeded, string? errorCode, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        ErrorCode = errorCode;
        Errors = errors;
    }

    public bool Succeeded { get; }

    public string? ErrorCode { get; }

    public IReadOnlyList<string> Errors { get; }

    public static ServiceResult Success() => new SuccessResult();

    public static ServiceResult Failure(string errorCode, params string[] errors) => new FailureResult(errorCode, errors);

    private sealed class SuccessResult : ServiceResult
    {
        public SuccessResult() : base(true, null, []) { }
    }

    private sealed class FailureResult : ServiceResult
    {
        public FailureResult(string errorCode, string[] errors) : base(false, errorCode, errors) { }
    }
}

/// <summary>
/// Generic service result with a value.
/// </summary>
public sealed class ServiceResult<T> : ServiceResult
{
    private ServiceResult(bool succeeded, T? value, string? errorCode, IReadOnlyList<string> errors)
        : base(succeeded, errorCode, errors)
    {
        Value = value;
    }

    public T? Value { get; }

    public static ServiceResult<T> Success(T value) =>
        new(true, value, null, []);

    public new static ServiceResult<T> Failure(string errorCode, params string[] errors) =>
        new(false, default, errorCode, errors);
}
