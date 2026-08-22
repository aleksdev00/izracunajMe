using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.Parts;

public static class PartPresentation
{
    public static string Dimensions(decimal length, decimal width) =>
        $"{NumericPresentation.Decimal(length)} × {NumericPresentation.Decimal(width)} mm";

    public static string Material(Material material) => string.Join(" · ",
        new[] { material.Name, NumericPresentation.Decimal(material.Thickness) + " mm" }.Where(x => !string.IsNullOrWhiteSpace(x)));

    public static string MaterialMetadata(Material material) => string.Join(" · ",
        new[] { material.Code, Features.Materials.MaterialPresentation.TypeName(material.Type), NumericPresentation.Decimal(material.Thickness) + " mm" }.Where(x => !string.IsNullOrWhiteSpace(x)));

    public static string EdgeSummary(IEnumerable<EdgeBandAssignment> assignments)
    {
        var sides=assignments.Select(x=>x.Side).Distinct().OrderBy(SortSide).Select(SideName).ToArray();
        return sides.Length==0?"Bez kanta":$"Kant: {string.Join(", ",sides)}";
    }

    public static string SideName(EdgeSide side)=>side switch
    {
        EdgeSide.Top=>"Gore", EdgeSide.Right=>"Desno", EdgeSide.Bottom=>"Dole", EdgeSide.Left=>"Levo", _=>string.Empty
    };

    public static string? ValidationMessage(IEnumerable<ValidationError> errors, ValidationErrorCode code) =>
        errors.Any(x=>x.Code==code)?Message(code):null;

    public static string Message(ValidationErrorCode code)=>code switch
    {
        ValidationErrorCode.PartNameRequired=>"Unesi naziv dela.",
        ValidationErrorCode.PartQuantityInvalid=>"Količina mora biti najmanje 1.",
        ValidationErrorCode.PartLengthInvalid=>"Dužina mora biti veća od 0.",
        ValidationErrorCode.PartWidthInvalid=>"Širina mora biti veća od 0.",
        ValidationErrorCode.PartMaterialRequired=>"Materijal je obavezan.",
        _=>string.Empty
    };

    private static int SortSide(EdgeSide side)=>side switch { EdgeSide.Top=>0,EdgeSide.Right=>1,EdgeSide.Bottom=>2,EdgeSide.Left=>3,_=>4 };
}
