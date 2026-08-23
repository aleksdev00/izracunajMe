using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.Elements;

public static class ElementPresentation
{
    public static bool TryParseDimension(string? text, out decimal value) => NumericPresentation.TryParseDecimal(text, out value);

    public static string Dimensions(decimal width, decimal height, decimal? depth = null) =>
        depth.HasValue
            ? $"{NumericPresentation.Decimal(width)} × {NumericPresentation.Decimal(height)} × {NumericPresentation.Decimal(depth.Value)} mm"
            : $"{NumericPresentation.Decimal(width)} × {NumericPresentation.Decimal(height)} mm";

    public static string? ValidationMessage(IEnumerable<ValidationError> errors, ValidationErrorCode code) =>
        errors.Any(x => x.Code == code) ? code switch
        {
            ValidationErrorCode.ElementNameRequired => "Unesi naziv elementa.",
            ValidationErrorCode.ElementWidthInvalid => "Širina mora biti veća od 0.",
            ValidationErrorCode.ElementHeightInvalid => "Visina mora biti veća od 0.",
            ValidationErrorCode.ElementDepthInvalid => "Dubina mora biti veća od 0.",
            _ => null
        } : null;
}
