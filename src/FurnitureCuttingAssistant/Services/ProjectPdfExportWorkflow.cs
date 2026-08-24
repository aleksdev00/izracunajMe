using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Navigation;
using Microsoft.Extensions.Logging;

namespace FurnitureCuttingAssistant.Services;

public sealed class ProjectPdfExportWorkflow(IFinalPartsListService finalParts, IProjectProductionSummaryService productionSummary,
    IPdfExportService pdfExport, IDocumentProfileService documentProfile, IAppNavigationService navigation,
    ILogger<ProjectPdfExportWorkflow> logger) : IProjectPdfExportWorkflow
{
    public async Task ExportAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        try
        {
            var list = await finalParts.ComposeAsync(projectId, cancellationToken);
            if (list is null) throw new InvalidOperationException("Project is unavailable.");
            if (list.DistinctPartCount == 0) { await navigation.ShowMessageAsync("Izvoz PDF-a", "Nema delova za izvoz."); return; }
            var profile = documentProfile.Get();
            if (string.IsNullOrWhiteSpace(profile.DocumentDisplayName))
            {
                var enteredName = await navigation.PromptForDocumentDisplayNameAsync();
                if (string.IsNullOrWhiteSpace(enteredName)) return;
                profile = profile with { DocumentDisplayName = enteredName.Trim() }; documentProfile.Save(profile);
            }
            var summary = await productionSummary.GetAsync(projectId, cancellationToken) ?? throw new InvalidOperationException("Production summary is unavailable.");
            var path = await pdfExport.ExportAsync(list, summary, profile, FileSystem.CacheDirectory, cancellationToken);
            await Share.Default.RequestAsync(new ShareFileRequest { Title = $"Lista delova — {list.ProjectName}", File = new ShareFile(path, "application/pdf") });
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (Exception exception)
        {
            logger.LogError(exception, "PDF export/share failed for project {ProjectId}", projectId);
            await navigation.ShowMessageAsync("Izvoz PDF-a", "PDF nije moguće napraviti.\nPokušaj ponovo.");
        }
    }
}
