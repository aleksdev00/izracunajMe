using FurnitureCuttingAssistant.Core.Application.Calculations;

namespace FurnitureCuttingAssistant.Features.Parts;

/// <summary>Transient editor preview state. It has no persistence dependency or save side effects.</summary>
public sealed class PartEditorCalculationSession(IPartDimensionCalculationService service)
{
    public PartDimensionCalculationResult? Preview { get; private set; }

    public PartDimensionCalculationResult Calculate(PartDimensionCalculationRequest request)
        => Preview=service.Calculate(request);

    public void Reset()=>Preview=null;
}
