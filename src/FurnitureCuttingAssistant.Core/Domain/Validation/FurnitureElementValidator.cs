using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class FurnitureElementValidator
{
    public static ValidationResult Validate(FurnitureElement element)
    {
        ArgumentNullException.ThrowIfNull(element);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(element.Name) || element.Name.Trim().Length > ProductionInputLimits.NameLength)
            errors.Add(new(ValidationErrorCode.ElementNameRequired, nameof(FurnitureElement.Name)));
        if (element.Width is null or <= 0 or > ProductionInputLimits.DimensionMillimetres)
            errors.Add(new(ValidationErrorCode.ElementWidthInvalid, nameof(FurnitureElement.Width)));
        if (element.Height is null or <= 0 or > ProductionInputLimits.DimensionMillimetres)
            errors.Add(new(ValidationErrorCode.ElementHeightInvalid, nameof(FurnitureElement.Height)));
        if (element.Depth is <= 0 or > ProductionInputLimits.DimensionMillimetres)
            errors.Add(new(ValidationErrorCode.ElementDepthInvalid, nameof(FurnitureElement.Depth)));

        return ValidationResult.FromErrors(errors);
    }
}
