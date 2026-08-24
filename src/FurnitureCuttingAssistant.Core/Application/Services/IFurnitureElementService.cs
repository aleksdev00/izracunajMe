using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IFurnitureElementService
{
    Task<IReadOnlyList<FurnitureElement>> GetElementsAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<FurnitureElement?> GetElementAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApplicationResult<FurnitureElement>> CreateElementAsync(FurnitureElement element, CancellationToken cancellationToken = default);
    Task<ApplicationResult<FurnitureElement>> UpdateElementAsync(Guid id, FurnitureElement element, CancellationToken cancellationToken = default);
    Task<ApplicationResult<FurnitureElement>> DuplicateElementAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ApplicationResult<bool>> DeleteElementAsync(Guid id, CancellationToken cancellationToken = default);
}
