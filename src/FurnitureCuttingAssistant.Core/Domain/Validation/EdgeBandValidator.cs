using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class EdgeBandValidator
{
    public static ValidationResult Validate(EdgeBand edgeBand)
    {
        ArgumentNullException.ThrowIfNull(edgeBand);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(edgeBand.Name) || edgeBand.Name.Trim().Length > ProductionInputLimits.NameLength)
            errors.Add(new(ValidationErrorCode.EdgeBandNameRequired, nameof(EdgeBand.Name)));
        if (edgeBand.Thickness is <= 0 or > ProductionInputLimits.ThicknessMillimetres)
            errors.Add(new(ValidationErrorCode.EdgeBandThicknessInvalid, nameof(EdgeBand.Thickness)));

        return ValidationResult.FromErrors(errors);
    }
}
