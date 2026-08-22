using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class PartValidator
{
    public static ValidationResult Validate(Part part)
    {
        ArgumentNullException.ThrowIfNull(part);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(part.Name))
            errors.Add(new(ValidationErrorCode.PartNameRequired, nameof(Part.Name)));
        if (part.Quantity < 1)
            errors.Add(new(ValidationErrorCode.PartQuantityInvalid, nameof(Part.Quantity)));
        if (part.Length <= 0)
            errors.Add(new(ValidationErrorCode.PartLengthInvalid, nameof(Part.Length)));
        if (part.Width <= 0)
            errors.Add(new(ValidationErrorCode.PartWidthInvalid, nameof(Part.Width)));
        if (part.MaterialId == Guid.Empty)
            errors.Add(new(ValidationErrorCode.PartMaterialRequired, nameof(Part.MaterialId)));

        return ValidationResult.FromErrors(errors);
    }
}
