using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class ProjectProductionOverviewService(
    IFinalPartsListRepository repository,
    IProjectProductionSummaryService productionSummary,
    IDocumentProfileService documentProfile) : IProjectProductionOverviewService
{
    public async Task<ProjectProductionOverview?> ComposeAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var source = await repository.GetSourceAsync(projectId, cancellationToken).ConfigureAwait(false);
        if (source is null) return null;
        var summary = await productionSummary.GetAsync(projectId, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("Production summary is unavailable.");

        var warnings = new List<ProductionOverviewWarning>();
        var elements = source.Elements ?? source.Parts.Select(x => x.Element).DistinctBy(x => x.Id).ToArray();
        if (elements.Count == 0)
            warnings.Add(new("Projekat nema nijedan element.", ProductionOverviewWarningTarget.Project, projectId));
        foreach (var element in elements.Where(element => source.Parts.All(part => part.Element.Id != element.Id)))
            warnings.Add(new($"Element \"{element.Name}\" nema nijedan deo.", ProductionOverviewWarningTarget.Element, element.Id));
        if (source.Parts.Count == 0)
            warnings.Add(new("Projekat ne sadrži nijedan deo.", ProductionOverviewWarningTarget.Project, projectId));
        foreach (var item in source.Parts)
        {
            if (item.Material is null)
                warnings.Add(new($"Deo \"{item.Part.Name}\" nema izabran materijal.", ProductionOverviewWarningTarget.Part, item.Part.Id));
            if (item.Part.Quantity <= 0)
                warnings.Add(new($"Deo \"{item.Part.Name}\" nema ispravnu količinu.", ProductionOverviewWarningTarget.Part, item.Part.Id));
            if (item.Part.Length <= 0 || item.Part.Width <= 0)
                warnings.Add(new($"Deo \"{item.Part.Name}\" nema ispravne dimenzije.", ProductionOverviewWarningTarget.Part, item.Part.Id));
        }
        if (string.IsNullOrWhiteSpace(documentProfile.Get().DocumentDisplayName))
            warnings.Add(new("Nedostaje naziv za zaglavlje PDF dokumenta.", ProductionOverviewWarningTarget.Project, projectId));

        return new(projectId, source.ProjectName, source.ProjectNote, source.IsArchived, source.ElementCount,
            source.Parts.Count, source.Parts.Sum(x => x.Part.Quantity), summary.Materials, summary.EdgeBands, warnings);
    }
}
