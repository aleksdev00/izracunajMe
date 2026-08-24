using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class MaterialValidator
{
    public static ValidationResult Validate(Material material)
    {
        ArgumentNullException.ThrowIfNull(material);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(material.Name) || material.Name.Trim().Length > ProductionInputLimits.NameLength)
            errors.Add(new(ValidationErrorCode.MaterialNameRequired, nameof(Material.Name)));
        if (material.Thickness is <= 0 or > ProductionInputLimits.ThicknessMillimetres)
            errors.Add(new(ValidationErrorCode.MaterialThicknessInvalid, nameof(Material.Thickness)));

        return ValidationResult.FromErrors(errors);
    }
}
