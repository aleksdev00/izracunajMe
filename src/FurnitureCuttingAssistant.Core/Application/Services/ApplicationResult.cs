using FurnitureCuttingAssistant.Core.Application.Validation;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class ApplicationResult<T>
{
    private ApplicationResult(T? value, ApplicationErrorCode errorCode, IReadOnlyCollection<ValidationError> errors)
    {
        Value = value;
        ErrorCode = errorCode;
        Errors = errors;
    }

    public bool IsSuccess => ErrorCode == ApplicationErrorCode.None;
    public T? Value { get; }
    public ApplicationErrorCode ErrorCode { get; }
    public IReadOnlyCollection<ValidationError> Errors { get; }

    public static ApplicationResult<T> Success(T value) => new(value, ApplicationErrorCode.None, Array.Empty<ValidationError>());
    public static ApplicationResult<T> ValidationFailure(ValidationResult validation) => new(default, ApplicationErrorCode.Validation, validation.Errors);
    public static ApplicationResult<T> NotFound() => new(default, ApplicationErrorCode.NotFound, Array.Empty<ValidationError>());
    public static ApplicationResult<T> Conflict() => new(default, ApplicationErrorCode.Conflict, Array.Empty<ValidationError>());
}
