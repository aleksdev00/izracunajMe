namespace FurnitureCuttingAssistant.Core.Application.Calculations;

public interface IPartDimensionCalculationService
{
    PartDimensionCalculationResult Calculate(PartDimensionCalculationRequest request);
}
