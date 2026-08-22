using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class EdgeBandValidator
{
    public static ValidationResult Validate(EdgeBand edgeBand)
    {
        ArgumentNullException.ThrowIfNull(edgeBand);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(edgeBand.Name))
            errors.Add(new(ValidationErrorCode.EdgeBandNameRequired, nameof(EdgeBand.Name)));
        if (edgeBand.Thickness <= 0)
            errors.Add(new(ValidationErrorCode.EdgeBandThicknessInvalid, nameof(EdgeBand.Thickness)));

        return ValidationResult.FromErrors(errors);
    }
}
