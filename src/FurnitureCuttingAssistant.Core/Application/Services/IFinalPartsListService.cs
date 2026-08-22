using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IFinalPartsListService
{
    Task<FinalPartsList?> ComposeAsync(Guid projectId, CancellationToken cancellationToken = default);
}
