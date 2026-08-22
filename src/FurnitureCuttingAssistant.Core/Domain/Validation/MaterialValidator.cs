using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Domain.Validation;

public static class MaterialValidator
{
    public static ValidationResult Validate(Material material)
    {
        ArgumentNullException.ThrowIfNull(material);

        var errors = new List<ValidationError>();

        if (string.IsNullOrWhiteSpace(material.Name))
            errors.Add(new(ValidationErrorCode.MaterialNameRequired, nameof(Material.Name)));
        if (material.Thickness <= 0)
            errors.Add(new(ValidationErrorCode.MaterialThicknessInvalid, nameof(Material.Thickness)));

        return ValidationResult.FromErrors(errors);
    }
}
