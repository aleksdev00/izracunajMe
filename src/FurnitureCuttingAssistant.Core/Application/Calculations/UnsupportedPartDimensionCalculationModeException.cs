namespace FurnitureCuttingAssistant.Core.Application.Calculations;

public sealed class UnsupportedPartDimensionCalculationModeException(PartDimensionCalculationMode mode)
    : InvalidOperationException($"Part dimension calculation mode '{mode}' is not implemented.")
{
    public PartDimensionCalculationMode Mode { get; } = mode;
}
