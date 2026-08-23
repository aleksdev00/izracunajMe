using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IPdfExportService
{
    Task<string> ExportAsync(FinalPartsList list, string outputDirectory, CancellationToken cancellationToken = default);
}
