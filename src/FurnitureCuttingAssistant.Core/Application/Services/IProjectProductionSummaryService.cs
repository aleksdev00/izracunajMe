using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IProjectProductionSummaryService
{
    Task<ProjectProductionSummary?> GetAsync(Guid projectId, CancellationToken cancellationToken = default);
}
