using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.Materials;

public static class MaterialPresentation
{
    public static string TypeName(MaterialType type) => type switch
    {
        MaterialType.Chipboard => "Iverica",
        MaterialType.Worktop => "Radna ploča",
        MaterialType.HdfHardboard => "HDF / Lesonit",
        MaterialType.Mdf => "MDF",
        _ => "Ostalo"
    };

    public static string Thickness(decimal value) => $"{NumericPresentation.Decimal(value)} mm";

    public static bool TryParseThickness(string? text, out decimal value)
    {
        return NumericPresentation.TryParseDecimal(text, out value);
    }

    public static string? ValidationMessage(IEnumerable<ValidationError> errors, ValidationErrorCode code) =>
        errors.Any(x => x.Code == code) ? code switch
        {
            ValidationErrorCode.MaterialNameRequired => "Unesi naziv materijala.",
            ValidationErrorCode.MaterialThicknessInvalid => "Debljina mora biti veća od 0.",
            _ => null
        } : null;
}
