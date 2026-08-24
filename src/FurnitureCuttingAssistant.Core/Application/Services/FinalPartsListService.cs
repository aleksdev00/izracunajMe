using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class FinalPartsListService(IFinalPartsListRepository repository) : IFinalPartsListService
{
    public async Task<FinalPartsList?> ComposeAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var source = await repository.GetSourceAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (source is null) return null;

        var orderedParts = source.Parts
            .OrderBy(x => x.Element.SortOrder)
            .ThenBy(x => x.Element.CreatedAt)
            .ThenBy(x => x.Element.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Part.SortOrder)
            .ThenBy(x => x.Part.CreatedAt)
            .ThenBy(x => x.Part.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Part.Length)
            .ThenBy(x => x.Part.Width)
            .ThenBy(x => x.Part.Quantity)
            .ToArray();

        var groups = orderedParts
            .GroupBy(x => x.Part.MaterialId)
            .Select(group =>
            {
                var material = group.Select(x => x.Material).FirstOrDefault(x => x is not null);
                var items = group.Select(x => new FinalPartItem(
                    x.Part.Id,
                    x.Element.Id,
                    x.Element.Name,
                    x.Part.Name,
                    x.Part.Quantity,
                    x.Part.Length,
                    x.Part.Width,
                    x.EdgeBands
                        .OrderBy(edge => SideOrder(edge.Assignment.Side))
                        .Select(edge => new FinalEdgeBandInfo(
                            edge.Assignment.Side,
                            edge.Assignment.EdgeBandId,
                            edge.EdgeBand?.Name ?? "Nepoznat kant",
                            edge.EdgeBand?.Code,
                            edge.EdgeBand?.Type,
                            edge.EdgeBand?.Thickness))
                        .ToArray()))
                    .ToArray();

                return new FinalMaterialGroup(
                    group.Key,
                    material?.Name ?? "Nepoznat materijal",
                    material?.Code,
                    material?.Type,
                    material?.Thickness,
                    items);
            })
            .OrderBy(x => x.MaterialName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.MaterialCode ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.MaterialType)
            .ThenBy(x => x.MaterialThickness)
            .ToArray();

        return new FinalPartsList(
            source.ProjectId,
            source.ProjectName,
            source.ElementCount,
            orderedParts.Length,
            orderedParts.Sum(x => x.Part.Quantity),
            groups,
            source.ProjectNote);
    }

    private static int SideOrder(EdgeSide side) => side switch
    {
        EdgeSide.Top => 0,
        EdgeSide.Right => 1,
        EdgeSide.Bottom => 2,
        EdgeSide.Left => 3,
        _ => 4
    };
}
