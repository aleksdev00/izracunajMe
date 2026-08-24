using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Core.Domain.Validation;
using System.Text.RegularExpressions;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class PartService(IPartRepository repository,IEdgeBandRepository? edgeBands=null):IPartService
{
    private static readonly Regex CopySuffix = new(@"\s+-\s+kopija(?:\s+\d+)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);
    public Task<IReadOnlyList<Part>> GetPartsAsync(Guid elementId,CancellationToken ct=default)=>repository.GetByElementIdAsync(elementId,ct);
    public Task<Part?> GetPartAsync(Guid id,CancellationToken ct=default)=>repository.GetByIdAsync(id,ct);
    public async Task<ApplicationResult<Part>> CreatePartAsync(Part part,CancellationToken ct=default)
    {
        var validation=PartValidator.Validate(part); if(!validation.IsValid)return ApplicationResult<Part>.ValidationFailure(validation);
        if(part.Id==Guid.Empty)part.Id=Guid.NewGuid(); part.ValueOrigin=PartValueOrigin.Manual; part.IsManuallyModified=false;
        var existing=await repository.GetByElementIdAsync(part.FurnitureElementId,ct);
        part.SortOrder=existing.Count==0?0:existing.Max(x=>x.SortOrder)+1;
        var now=DateTimeOffset.UtcNow;part.CreatedAt=part.UpdatedAt=now;await repository.AddAsync(part,ct);return ApplicationResult<Part>.Success(part);
    }
    public async Task<ApplicationResult<Part>> UpdatePartAsync(Guid id,Part part,CancellationToken ct=default)
    {
        var validation=PartValidator.Validate(part);if(!validation.IsValid)return ApplicationResult<Part>.ValidationFailure(validation);
        var existing=await repository.GetByIdAsync(id,ct);if(existing is null)return ApplicationResult<Part>.NotFound();
        part.Id=id;part.FurnitureElementId=existing.FurnitureElementId;part.CreatedAt=existing.CreatedAt;part.UpdatedAt=DateTimeOffset.UtcNow;
        part.ValueOrigin=existing.ValueOrigin;part.IsManuallyModified=existing.IsManuallyModified;part.SortOrder=existing.SortOrder;
        part.EdgeBandAssignments=existing.EdgeBandAssignments;
        await repository.UpdateAsync(part,ct);return ApplicationResult<Part>.Success(part);
    }
    public async Task<ApplicationResult<Part>> CreatePartWithEdgeBandsAsync(Part part,IReadOnlyDictionary<EdgeSide,Guid> selections,CancellationToken ct=default)
    {
        if(part.Id==Guid.Empty)part.Id=Guid.NewGuid();
        if(!await ApplyEdgeSelectionsAsync(part,selections,ct))return ApplicationResult<Part>.NotFound();
        return await CreatePartAsync(part,ct);
    }
    public async Task<ApplicationResult<Part>> UpdatePartWithEdgeBandsAsync(Guid id,Part part,IReadOnlyDictionary<EdgeSide,Guid> selections,CancellationToken ct=default)
    {
        var validation=PartValidator.Validate(part);if(!validation.IsValid)return ApplicationResult<Part>.ValidationFailure(validation);
        var existing=await repository.GetByIdAsync(id,ct);if(existing is null)return ApplicationResult<Part>.NotFound();
        part.Id=id;part.FurnitureElementId=existing.FurnitureElementId;part.CreatedAt=existing.CreatedAt;part.UpdatedAt=DateTimeOffset.UtcNow;
        part.ValueOrigin=existing.ValueOrigin;part.IsManuallyModified=existing.IsManuallyModified;part.SortOrder=existing.SortOrder;
        if(!await ApplyEdgeSelectionsAsync(part,selections,ct))return ApplicationResult<Part>.NotFound();
        await repository.UpdateAsync(part,ct);return ApplicationResult<Part>.Success(part);
    }
    private async Task<bool> ApplyEdgeSelectionsAsync(Part part,IReadOnlyDictionary<EdgeSide,Guid> selections,CancellationToken ct)
    {
        if(selections.Any(x=>!Enum.IsDefined(x.Key)||x.Value==Guid.Empty))return false;
        if(edgeBands is not null)foreach(var id in selections.Values.Distinct())if(await edgeBands.GetByIdAsync(id,ct) is null)return false;
        var now=DateTimeOffset.UtcNow;
        part.EdgeBandAssignments=selections.Select(x=>new EdgeBandAssignment{Id=Guid.NewGuid(),PartId=part.Id,Side=x.Key,EdgeBandId=x.Value,CreatedAt=now,UpdatedAt=now}).ToList();
        return true;
    }
    public async Task<ApplicationResult<bool>> DeletePartAsync(Guid id,CancellationToken ct=default)
    {if(await repository.GetByIdAsync(id,ct) is null)return ApplicationResult<bool>.NotFound();await repository.DeleteAsync(id,ct);return ApplicationResult<bool>.Success(true);}
    public async Task<ApplicationResult<Part>> DuplicatePartAsync(Guid id,CancellationToken ct=default)
    {
        var source=await repository.GetByIdAsync(id,ct);if(source is null)return ApplicationResult<Part>.NotFound();
        var siblings=await repository.GetByElementIdAsync(source.FurnitureElementId,ct);
        var sortOrder=siblings.Count==0?0:siblings.Max(x=>x.SortOrder)+1;
        var name=NextCopyName(source.Name,siblings.Select(x=>x.Name));
        return ApplicationResult<Part>.Success(await repository.DuplicateAsync(id,Guid.NewGuid(),name,sortOrder,ct));
    }

    internal static string NextCopyName(string sourceName,IEnumerable<string> siblingNames)
    {
        var baseName=CopySuffix.Replace(sourceName.Trim(),string.Empty).Trim();
        if(baseName.Length==0)baseName=sourceName.Trim();
        var used=new HashSet<string>(siblingNames,StringComparer.OrdinalIgnoreCase);
        var candidate=$"{baseName} - kopija";
        if(!used.Contains(candidate))return candidate;
        for(var number=2;;number++){candidate=$"{baseName} - kopija {number}";if(!used.Contains(candidate))return candidate;}
    }
}
