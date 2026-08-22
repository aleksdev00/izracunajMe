using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IPartService
{
    Task<IReadOnlyList<Part>> GetPartsAsync(Guid elementId,CancellationToken cancellationToken=default);
    Task<Part?> GetPartAsync(Guid id,CancellationToken cancellationToken=default);
    Task<ApplicationResult<Part>> CreatePartAsync(Part part,CancellationToken cancellationToken=default);
    Task<ApplicationResult<Part>> UpdatePartAsync(Guid id,Part part,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> DeletePartAsync(Guid id,CancellationToken cancellationToken=default);
    Task<ApplicationResult<Part>> DuplicatePartAsync(Guid id,CancellationToken cancellationToken=default);
}
