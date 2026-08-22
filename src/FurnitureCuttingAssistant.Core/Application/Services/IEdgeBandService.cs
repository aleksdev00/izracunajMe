using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IEdgeBandService
{
    Task<IReadOnlyList<EdgeBand>> GetActiveEdgeBandsAsync(CancellationToken cancellationToken=default);
    Task<EdgeBand?> GetEdgeBandAsync(Guid id,CancellationToken cancellationToken=default);
    Task<IReadOnlyList<EdgeBand>> SearchEdgeBandsAsync(string? query,CancellationToken cancellationToken=default);
    Task<ApplicationResult<EdgeBand>> CreateEdgeBandAsync(EdgeBand edgeBand,CancellationToken cancellationToken=default);
    Task<ApplicationResult<EdgeBand>> UpdateEdgeBandAsync(Guid id,EdgeBand edgeBand,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> DeactivateEdgeBandAsync(Guid id,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> ReactivateEdgeBandAsync(Guid id,CancellationToken cancellationToken=default);
    Task<IReadOnlyList<EdgeBandAssignment>> GetAssignmentsAsync(Guid partId,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> SetEdgeBandAsync(Guid partId,EdgeSide side,Guid edgeBandId,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> RemoveEdgeBandAsync(Guid partId,EdgeSide side,CancellationToken cancellationToken=default);
}
