using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class ProjectProductionSummaryService(IFinalPartsListRepository repository) : IProjectProductionSummaryService
{
    public async Task<ProjectProductionSummary?> GetAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var source = await repository.GetSourceAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (source is null) return null;

        var materials = source.Parts
            .Where(x => x.Material is not null)
            .GroupBy(x => x.Material!.Id)
            .Select(group =>
            {
                var material = group.First().Material!;
                return new MaterialUsageSummary(
                    material.Id,
                    material.Name,
                    material.Thickness,
                    group.Select(x => x.Part.Id).Distinct().Count(),
                    group.Sum(x => x.Part.Quantity),
                    group.Sum(x => x.Part.Length * x.Part.Width * x.Part.Quantity) / 1_000_000m);
            })
            .OrderBy(x => x.MaterialName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.MaterialThicknessMm)
            .ToArray();

        var edgeBands = source.Parts
            .SelectMany(part => part.EdgeBands
                .Where(edge => edge.EdgeBand is not null)
                .Select(edge => new
                {
                    Band = edge.EdgeBand!,
                    LengthMm = SideLength(part.Part.Length, part.Part.Width, edge.Assignment.Side) * part.Part.Quantity
                }))
            .GroupBy(x => x.Band.Id)
            .Select(group =>
            {
                var band = group.First().Band;
                return new EdgeBandUsageSummary(
                    band.Id,
                    band.Name,
                    band.Thickness,
                    group.Sum(x => x.LengthMm) / 1_000m);
            })
            .OrderBy(x => x.EdgeBandName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(x => x.EdgeBandThicknessMm)
            .ToArray();

        return new ProjectProductionSummary(projectId, materials, edgeBands);
    }

    private static decimal SideLength(decimal length, decimal width, EdgeSide side) => side switch
    {
        EdgeSide.Top or EdgeSide.Bottom => length,
        EdgeSide.Left or EdgeSide.Right => width,
        _ => throw new ArgumentOutOfRangeException(nameof(side), side, null)
    };
}
