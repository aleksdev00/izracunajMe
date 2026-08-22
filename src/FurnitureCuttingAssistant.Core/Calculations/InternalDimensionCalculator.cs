namespace FurnitureCuttingAssistant.Core.Calculations;

public sealed class InternalDimensionCalculator : IInternalDimensionCalculator
{
    public CalculationResult<decimal> Calculate(
        decimal? externalDimension,
        decimal? firstBoundaryThickness,
        decimal? secondBoundaryThickness)
    {
        if (!externalDimension.HasValue || !firstBoundaryThickness.HasValue || !secondBoundaryThickness.HasValue)
            return CalculationResult<decimal>.Failure(CalculationErrorCode.MissingInput);

        if (externalDimension <= 0 || firstBoundaryThickness <= 0 || secondBoundaryThickness <= 0)
            return CalculationResult<decimal>.Failure(CalculationErrorCode.NonPositiveInput);

        var result = externalDimension.Value - firstBoundaryThickness.Value - secondBoundaryThickness.Value;
        return result > 0
            ? CalculationResult<decimal>.Success(result)
            : CalculationResult<decimal>.Failure(CalculationErrorCode.NonPositiveResult);
    }
}
