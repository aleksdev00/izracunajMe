using System.Globalization;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Features.Materials;

public static class MaterialPresentation
{
    private static readonly CultureInfo Serbian = CultureInfo.GetCultureInfo("sr-Latn-RS");

    public static string TypeName(MaterialType type) => type switch
    {
        MaterialType.Chipboard => "Iverica",
        MaterialType.Worktop => "Radna ploča",
        MaterialType.HdfHardboard => "HDF / Lesonit",
        MaterialType.Mdf => "MDF",
        _ => "Ostalo"
    };

    public static string Thickness(decimal value) => $"{value.ToString("0.############################", Serbian)} mm";

    public static bool TryParseThickness(string? text, out decimal value)
    {
        value = 0;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var normalized = text.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    public static string? ValidationMessage(IEnumerable<ValidationError> errors, ValidationErrorCode code) =>
        errors.Any(x => x.Code == code) ? code switch
        {
            ValidationErrorCode.MaterialNameRequired => "Unesi naziv materijala.",
            ValidationErrorCode.MaterialThicknessInvalid => "Debljina mora biti veća od 0.",
            _ => null
        } : null;
}
