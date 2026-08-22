namespace FurnitureCuttingAssistant.Core.Calculations;

public interface IInternalDimensionCalculator
{
    CalculationResult<decimal> Calculate(
        decimal? externalDimension,
        decimal? firstBoundaryThickness,
        decimal? secondBoundaryThickness);
}
