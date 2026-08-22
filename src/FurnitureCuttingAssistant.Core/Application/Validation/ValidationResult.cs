namespace FurnitureCuttingAssistant.Core.Application.Validation;

public sealed class ValidationResult
{
    private static readonly ValidationResult ValidResult = new([]);

    private ValidationResult(IReadOnlyCollection<ValidationError> errors)
    {
        Errors = errors;
    }

    public bool IsValid => Errors.Count == 0;

    public IReadOnlyCollection<ValidationError> Errors { get; }

    public static ValidationResult Valid() => ValidResult;

    public static ValidationResult Invalid(params ValidationError[] errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        if (errors.Length == 0)
        {
            throw new ArgumentException("At least one validation error is required.", nameof(errors));
        }

        return new ValidationResult(Array.AsReadOnly((ValidationError[])errors.Clone()));
    }

    public static ValidationResult FromErrors(IEnumerable<ValidationError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);

        var errorArray = errors.ToArray();
        return errorArray.Length == 0 ? Valid() : Invalid(errorArray);
    }
}
