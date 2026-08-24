using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Validation;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class FurnitureElementService(IFurnitureElementRepository repository) : IFurnitureElementService
{
    public Task<IReadOnlyList<FurnitureElement>> GetElementsAsync(Guid projectId, CancellationToken ct = default) => repository.GetByProjectIdAsync(projectId, ct);
    public Task<FurnitureElement?> GetElementAsync(Guid id, CancellationToken ct = default) => repository.GetByIdAsync(id, ct);
    public async Task<ApplicationResult<FurnitureElement>> CreateElementAsync(FurnitureElement element, CancellationToken ct = default)
    {
        var validation = FurnitureElementValidator.Validate(element);
        if (!validation.IsValid) return ApplicationResult<FurnitureElement>.ValidationFailure(validation);
        if (element.Id == Guid.Empty) element.Id = Guid.NewGuid();
        var existing = await repository.GetByProjectIdAsync(element.ProjectId, ct);
        element.SortOrder = existing.Count == 0 ? 0 : existing.Max(x => x.SortOrder) + 1;
        var now = DateTimeOffset.UtcNow; element.CreatedAt = element.UpdatedAt = now;
        await repository.AddAsync(element, ct);
        return ApplicationResult<FurnitureElement>.Success(element);
    }
    public async Task<ApplicationResult<FurnitureElement>> UpdateElementAsync(Guid id, FurnitureElement element, CancellationToken ct = default)
    {
        var validation = FurnitureElementValidator.Validate(element);
        if (!validation.IsValid) return ApplicationResult<FurnitureElement>.ValidationFailure(validation);
        var existing = await repository.GetByIdAsync(id, ct);
        if (existing is null) return ApplicationResult<FurnitureElement>.NotFound();
        element.Id=id; element.ProjectId=existing.ProjectId; element.CreatedAt=existing.CreatedAt; element.UpdatedAt=DateTimeOffset.UtcNow;
        await repository.UpdateAsync(element,ct); return ApplicationResult<FurnitureElement>.Success(element);
    }
    public async Task<ApplicationResult<FurnitureElement>> DuplicateElementAsync(Guid id, CancellationToken ct = default)
    {
        var source = await repository.GetByIdAsync(id, ct);
        if (source is null) return ApplicationResult<FurnitureElement>.NotFound();
        var siblings = await repository.GetByProjectIdAsync(source.ProjectId, ct);
        var baseName = $"{source.Name} - kopija";
        var name = baseName;
        for (var number = 2; siblings.Any(x => string.Equals(x.Name, name, StringComparison.CurrentCultureIgnoreCase)); number++)
            name = $"{baseName} {number}";
        var sortOrder = siblings.Count == 0 ? 0 : siblings.Max(x => x.SortOrder) + 1;
        return ApplicationResult<FurnitureElement>.Success(await repository.DuplicateAsync(id, Guid.NewGuid(), name, sortOrder, ct));
    }
    public async Task<ApplicationResult<bool>> DeleteElementAsync(Guid id,CancellationToken ct=default)
    { if(await repository.GetByIdAsync(id,ct) is null)return ApplicationResult<bool>.NotFound(); await repository.DeleteAsync(id,ct);return ApplicationResult<bool>.Success(true); }
}
