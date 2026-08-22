using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Entities;

namespace FurnitureCuttingAssistant.Data.Repositories;

public sealed class EdgeBandRepository(IDatabaseService database) : IEdgeBandRepository
{
    private const string Columns="id,name,code,type,thickness_mm,manufacturer,supplier,is_custom,is_active,created_at,updated_at";
    private async Task<IReadOnlyList<EdgeBand>> QueryAsync(string sql,object[] args,CancellationToken ct){var db=await database.GetConnectionAsync(ct);var rows=await db.QueryAsync<EdgeBandRow>(sql,args);return rows.Select(PersistenceMapper.EdgeBand).ToArray();}
    public Task<IReadOnlyList<EdgeBand>> GetAllActiveAsync(CancellationToken ct=default)=>QueryAsync($"SELECT {Columns} FROM edge_bands WHERE is_active=1 ORDER BY name COLLATE NOCASE,id",[],ct);
    public async Task<EdgeBand?> GetByIdAsync(Guid id,CancellationToken ct=default)=>(await QueryAsync($"SELECT {Columns} FROM edge_bands WHERE id=?",[PersistenceMapper.Guid(id)],ct)).FirstOrDefault();
    public Task<IReadOnlyList<EdgeBand>> SearchAsync(string? query,CancellationToken ct=default){if(string.IsNullOrWhiteSpace(query))return GetAllActiveAsync(ct);var p=$"%{EscapeLike(query.Trim())}%";return QueryAsync($"SELECT {Columns} FROM edge_bands WHERE is_active=1 AND (name LIKE ? ESCAPE '\\' COLLATE NOCASE OR code LIKE ? ESCAPE '\\' COLLATE NOCASE OR manufacturer LIKE ? ESCAPE '\\' COLLATE NOCASE) ORDER BY name COLLATE NOCASE,id",[p,p,p],ct);}
    public async Task AddAsync(EdgeBand v,CancellationToken ct=default){var db=await database.GetConnectionAsync(ct);await db.ExecuteAsync("INSERT INTO edge_bands(id,name,code,type,thickness_mm,manufacturer,supplier,is_custom,is_active,created_at,updated_at) VALUES(?,?,?,?,?,?,?,?,?,?,?)",PersistenceMapper.Guid(v.Id),v.Name,v.Code,PersistenceMapper.EdgeBandType(v.Type),v.Thickness,v.Manufacturer,v.Supplier,v.IsCustom?1:0,v.IsActive?1:0,PersistenceMapper.Time(v.CreatedAt),PersistenceMapper.Time(v.UpdatedAt));}
    public async Task UpdateAsync(EdgeBand v,CancellationToken ct=default){var db=await database.GetConnectionAsync(ct);await db.ExecuteAsync("UPDATE edge_bands SET name=?,code=?,type=?,thickness_mm=?,manufacturer=?,supplier=?,is_custom=?,is_active=?,updated_at=? WHERE id=?",v.Name,v.Code,PersistenceMapper.EdgeBandType(v.Type),v.Thickness,v.Manufacturer,v.Supplier,v.IsCustom?1:0,v.IsActive?1:0,PersistenceMapper.Time(v.UpdatedAt),PersistenceMapper.Guid(v.Id));}
    public async Task DeactivateAsync(Guid id,CancellationToken ct=default){var db=await database.GetConnectionAsync(ct);await db.ExecuteAsync("UPDATE edge_bands SET is_active=0 WHERE id=?",PersistenceMapper.Guid(id));}
    public async Task ReactivateAsync(Guid id,CancellationToken ct=default){var db=await database.GetConnectionAsync(ct);await db.ExecuteAsync("UPDATE edge_bands SET is_active=1 WHERE id=?",PersistenceMapper.Guid(id));}
    private static string EscapeLike(string v)=>v.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_");
}
