namespace FurnitureCuttingAssistant.Core.Application.Calculations;

public sealed class PartDimensionCalculationService : IPartDimensionCalculationService
{
    public PartDimensionCalculationResult Calculate(PartDimensionCalculationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.Mode != PartDimensionCalculationMode.Direct)
            throw new UnsupportedPartDimensionCalculationModeException(request.Mode);

        return new(
            request.EnteredDimension,
            request.EnteredDimension.Length,
            request.EnteredDimension.Width,
            request.Mode,
            AdjustmentApplied: false,
            Adjustments: []);
    }
}
