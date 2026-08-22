using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Features.Parts;

public sealed record PartCardModel(
    Guid Id,
    string Name,
    string QuantityText,
    string DimensionsText,
    string MaterialText,
    string EdgeBandSummaryText)
{
    public static PartCardModel From(Part part, Material? material) => new(
        part.Id,
        part.Name,
        part.Quantity.ToString(),
        PartPresentation.Dimensions(part.Length, part.Width),
        material is null ? "Materijal nije dostupan" : PartPresentation.Material(material),
        PartPresentation.EdgeSummary(part.EdgeBandAssignments));
}
