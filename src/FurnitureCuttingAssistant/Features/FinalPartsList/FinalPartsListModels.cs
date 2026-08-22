using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Features.EdgeBanding;
using FurnitureCuttingAssistant.Features.Materials;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.FinalPartsList;

public sealed record FinalMaterialGroupModel(
    Guid MaterialId,
    string Name,
    string Metadata,
    IReadOnlyList<FinalPartItemModel> Parts)
{
    public static FinalMaterialGroupModel From(FinalMaterialGroup group)
    {
        var metadata = group.MaterialType is null || group.MaterialThickness is null
            ? "Podaci o materijalu nisu dostupni"
            : string.Join(" · ", new[]
            {
                string.IsNullOrWhiteSpace(group.MaterialCode) ? null : group.MaterialCode,
                MaterialPresentation.TypeName(group.MaterialType.Value),
                MaterialPresentation.Thickness(group.MaterialThickness.Value)
            }.Where(x => x is not null));
        return new(group.MaterialId, group.MaterialName, metadata, group.Parts.Select(FinalPartItemModel.From).ToArray());
    }
}

public sealed record FinalPartItemModel(
    Guid PartId,
    string ElementName,
    string PartName,
    string DimensionsText,
    string QuantityText,
    bool HasEdgeBands,
    IReadOnlyList<FinalEdgeBandRowModel> EdgeBands)
{
    public static FinalPartItemModel From(FinalPartItem item) => new(
        item.PartId,
        item.ElementName,
        item.PartName,
        $"{NumericPresentation.Decimal(item.Length)} × {NumericPresentation.Decimal(item.Width)} mm",
        $"{item.Quantity} kom",
        item.EdgeBands.Count > 0,
        item.EdgeBands.Select(FinalEdgeBandRowModel.From).ToArray());
}

public sealed record FinalEdgeBandRowModel(string Text)
{
    public static FinalEdgeBandRowModel From(FinalEdgeBandInfo edge)
    {
        var band = edge.EdgeBandThickness is null
            ? edge.EdgeBandName
            : $"{edge.EdgeBandName} {NumericPresentation.Decimal(edge.EdgeBandThickness.Value)} mm";
        return new($"{EdgeBandPresentation.SideName(edge.Side)} — {band}");
    }
}
