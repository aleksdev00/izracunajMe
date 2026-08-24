using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IProjectProductionOverviewService
{
    Task<ProjectProductionOverview?> ComposeAsync(Guid projectId, CancellationToken cancellationToken = default);
}
