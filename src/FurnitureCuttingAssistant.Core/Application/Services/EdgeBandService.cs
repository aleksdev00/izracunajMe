using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Core.Domain.Validation;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class EdgeBandService(IEdgeBandRepository bands,IPartRepository parts):IEdgeBandService
{
    public Task<IReadOnlyList<EdgeBand>> GetActiveEdgeBandsAsync(CancellationToken ct=default)=>bands.GetAllActiveAsync(ct);
    public Task<EdgeBand?> GetEdgeBandAsync(Guid id,CancellationToken ct=default)=>bands.GetByIdAsync(id,ct);
    public Task<IReadOnlyList<EdgeBand>> SearchEdgeBandsAsync(string? query,CancellationToken ct=default)=>bands.SearchAsync(query,ct);
    public Task<IReadOnlyList<EdgeBandAssignment>> GetAssignmentsAsync(Guid partId,CancellationToken ct=default)=>parts.GetEdgeAssignmentsAsync(partId,ct);
    public async Task<ApplicationResult<EdgeBand>> CreateEdgeBandAsync(EdgeBand band,CancellationToken ct=default)
    {var v=EdgeBandValidator.Validate(band);if(!v.IsValid)return ApplicationResult<EdgeBand>.ValidationFailure(v);if(band.Id==Guid.Empty)band.Id=Guid.NewGuid();var now=DateTimeOffset.UtcNow;band.CreatedAt=band.UpdatedAt=now;band.IsActive=true;await bands.AddAsync(band,ct);return ApplicationResult<EdgeBand>.Success(band);}
    public async Task<ApplicationResult<EdgeBand>> UpdateEdgeBandAsync(Guid id,EdgeBand band,CancellationToken ct=default)
    {var v=EdgeBandValidator.Validate(band);if(!v.IsValid)return ApplicationResult<EdgeBand>.ValidationFailure(v);var old=await bands.GetByIdAsync(id,ct);if(old is null)return ApplicationResult<EdgeBand>.NotFound();band.Id=id;band.CreatedAt=old.CreatedAt;band.UpdatedAt=DateTimeOffset.UtcNow;await bands.UpdateAsync(band,ct);return ApplicationResult<EdgeBand>.Success(band);}
    public async Task<ApplicationResult<bool>> DeactivateEdgeBandAsync(Guid id,CancellationToken ct=default)
    {if(await bands.GetByIdAsync(id,ct) is null)return ApplicationResult<bool>.NotFound();await bands.DeactivateAsync(id,ct);return ApplicationResult<bool>.Success(true);}
    public async Task<ApplicationResult<bool>> ReactivateEdgeBandAsync(Guid id,CancellationToken ct=default)
    {if(await bands.GetByIdAsync(id,ct) is null)return ApplicationResult<bool>.NotFound();await bands.ReactivateAsync(id,ct);return ApplicationResult<bool>.Success(true);}
    public async Task<ApplicationResult<bool>> SetEdgeBandAsync(Guid partId,EdgeSide side,Guid edgeBandId,CancellationToken ct=default)
    {var assignment=new EdgeBandAssignment{PartId=partId,Side=side,EdgeBandId=edgeBandId};var v=EdgeBandAssignmentValidator.Validate(assignment);if(!v.IsValid)return ApplicationResult<bool>.ValidationFailure(v);if(await parts.GetByIdAsync(partId,ct) is null||await bands.GetByIdAsync(edgeBandId,ct) is null)return ApplicationResult<bool>.NotFound();await parts.SetEdgeBandAsync(partId,side,edgeBandId,ct);return ApplicationResult<bool>.Success(true);}
    public async Task<ApplicationResult<bool>> RemoveEdgeBandAsync(Guid partId,EdgeSide side,CancellationToken ct=default)
    {var assignment=new EdgeBandAssignment{PartId=partId,Side=side,EdgeBandId=Guid.NewGuid()};var v=EdgeBandAssignmentValidator.Validate(assignment);if(!v.IsValid)return ApplicationResult<bool>.ValidationFailure(v);if(await parts.GetByIdAsync(partId,ct) is null)return ApplicationResult<bool>.NotFound();await parts.RemoveEdgeBandAsync(partId,side,ct);return ApplicationResult<bool>.Success(true);}
}
