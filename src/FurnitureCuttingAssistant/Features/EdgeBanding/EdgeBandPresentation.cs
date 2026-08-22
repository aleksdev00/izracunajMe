using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.EdgeBanding;

public static class EdgeBandPresentation
{
    public static string SideName(EdgeSide side)=>side switch {EdgeSide.Top=>"Gore",EdgeSide.Right=>"Desno",EdgeSide.Bottom=>"Dole",EdgeSide.Left=>"Levo",_=>string.Empty};
    public static string EdgeTitle(EdgeSide side)=>side switch {EdgeSide.Top=>"Gornja ivica",EdgeSide.Right=>"Desna ivica",EdgeSide.Bottom=>"Donja ivica",EdgeSide.Left=>"Leva ivica",_=>"Ivica"};
    public static string TypeName(EdgeBandType type)=>type switch {EdgeBandType.Abs=>"ABS",EdgeBandType.Pvc=>"PVC",EdgeBandType.Melamine=>"Melaminski",EdgeBandType.Veneer=>"Furnirski",EdgeBandType.Other=>"Ostalo",_=>string.Empty};
    public static string Thickness(decimal value)=>$"{NumericPresentation.Decimal(value)} mm";
    public static string? ValidationMessage(IEnumerable<ValidationError> errors,ValidationErrorCode code)=>errors.Any(x=>x.Code==code)?Message(code):null;
    public static string Message(ValidationErrorCode code)=>code switch {ValidationErrorCode.EdgeBandNameRequired=>"Unesi naziv kanta.",ValidationErrorCode.EdgeBandThicknessInvalid=>"Debljina kanta mora biti veća od 0.",_=>string.Empty};
}
