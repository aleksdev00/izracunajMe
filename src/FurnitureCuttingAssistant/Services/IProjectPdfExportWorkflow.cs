namespace FurnitureCuttingAssistant.Services;

public interface IProjectPdfExportWorkflow
{
    Task ExportAsync(Guid projectId, CancellationToken cancellationToken = default);
}
