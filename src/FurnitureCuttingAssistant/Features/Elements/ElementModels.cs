using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Features.Elements;

public sealed record ElementCardModel(Guid Id, string Name, string DimensionsText)
{
    public static ElementCardModel From(FurnitureElement element) => new(
        element.Id,
        element.Name,
        ElementPresentation.Dimensions(element.Width!.Value, element.Height!.Value, element.Depth!.Value));
}
