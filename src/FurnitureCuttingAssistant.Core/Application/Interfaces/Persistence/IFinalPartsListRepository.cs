using FurnitureCuttingAssistant.Core.Application.Models;

namespace FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;

public interface IFinalPartsListRepository
{
    Task<FinalPartsListSource?> GetSourceAsync(Guid projectId, CancellationToken cancellationToken = default);
}
