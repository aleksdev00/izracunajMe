using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;

public interface IFurnitureElementRepository
{
    Task<IReadOnlyList<FurnitureElement>> GetByProjectIdAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task<FurnitureElement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(FurnitureElement element, CancellationToken cancellationToken = default);
    Task UpdateAsync(FurnitureElement element, CancellationToken cancellationToken = default);
    Task<FurnitureElement> DuplicateAsync(Guid id, Guid newId, string newName, int sortOrder, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
