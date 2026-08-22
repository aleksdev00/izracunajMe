using FurnitureCuttingAssistant.Core.Calculations;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.Parts;

public enum PartDimensionTarget
{
    Length,
    Width
}

public sealed class PartDimensionCalculationSession(IInternalDimensionCalculator calculator)
{
    public CalculationResult<decimal> Calculate(string? externalDimension, string? firstThickness, string? secondThickness)
    {
        decimal? external = NumericPresentation.TryParseDecimal(externalDimension, out var parsedExternal) ? parsedExternal : null;
        decimal? first = NumericPresentation.TryParseDecimal(firstThickness, out var parsedFirst) ? parsedFirst : null;
        decimal? second = NumericPresentation.TryParseDecimal(secondThickness, out var parsedSecond) ? parsedSecond : null;
        return calculator.Calculate(external, first, second);
    }

    public static void Apply(PartDimensionTarget target, decimal value, ref string lengthText, ref string widthText)
    {
        var formatted = NumericPresentation.Decimal(value);
        if (target == PartDimensionTarget.Length) lengthText = formatted;
        else widthText = formatted;
    }
}
