using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Entities;

namespace FurnitureCuttingAssistant.Data.Repositories;

public sealed class MaterialRepository(IDatabaseService database) : IMaterialRepository
{
    private const string Columns = "id,name,code,type,thickness_mm,manufacturer,supplier,is_custom,is_active,created_at,updated_at";
    private async Task<IReadOnlyList<Material>> QueryAsync(string sql, object[] args, CancellationToken ct) { var db=await database.GetConnectionAsync(ct); var rows=await db.QueryAsync<MaterialRow>(sql,args); return rows.Select(PersistenceMapper.Material).ToArray(); }
    public Task<IReadOnlyList<Material>> GetAllActiveAsync(CancellationToken ct=default) => QueryAsync($"SELECT {Columns} FROM materials WHERE is_active=1 ORDER BY name COLLATE NOCASE,id", [], ct);
    public async Task<Material?> GetByIdAsync(Guid id,CancellationToken ct=default) => (await QueryAsync($"SELECT {Columns} FROM materials WHERE id=?", [PersistenceMapper.Guid(id)],ct)).FirstOrDefault();
    public Task<IReadOnlyList<Material>> SearchAsync(string? query,CancellationToken ct=default)
    {
        if (string.IsNullOrWhiteSpace(query)) return GetAllActiveAsync(ct);
        var pattern=$"%{EscapeLike(query.Trim())}%";
        return QueryAsync($"SELECT {Columns} FROM materials WHERE is_active=1 AND (name LIKE ? ESCAPE '\\' COLLATE NOCASE OR code LIKE ? ESCAPE '\\' COLLATE NOCASE OR manufacturer LIKE ? ESCAPE '\\' COLLATE NOCASE) ORDER BY name COLLATE NOCASE,id", [pattern,pattern,pattern],ct);
    }
    public async Task AddAsync(Material v,CancellationToken ct=default) { var db=await database.GetConnectionAsync(ct); await db.ExecuteAsync("INSERT INTO materials(id,name,code,type,thickness_mm,manufacturer,supplier,is_custom,is_active,created_at,updated_at) VALUES(?,?,?,?,?,?,?,?,?,?,?)",PersistenceMapper.Guid(v.Id),v.Name,v.Code,PersistenceMapper.MaterialType(v.Type),v.Thickness,v.Manufacturer,v.Supplier,v.IsCustom?1:0,v.IsActive?1:0,PersistenceMapper.Time(v.CreatedAt),PersistenceMapper.Time(v.UpdatedAt)); }
    public async Task UpdateAsync(Material v,CancellationToken ct=default) { var db=await database.GetConnectionAsync(ct); await db.ExecuteAsync("UPDATE materials SET name=?,code=?,type=?,thickness_mm=?,manufacturer=?,supplier=?,is_custom=?,is_active=?,updated_at=? WHERE id=?",v.Name,v.Code,PersistenceMapper.MaterialType(v.Type),v.Thickness,v.Manufacturer,v.Supplier,v.IsCustom?1:0,v.IsActive?1:0,PersistenceMapper.Time(v.UpdatedAt),PersistenceMapper.Guid(v.Id)); }
    public async Task DeactivateAsync(Guid id,CancellationToken ct=default) { var db=await database.GetConnectionAsync(ct); await db.ExecuteAsync("UPDATE materials SET is_active=0 WHERE id=?",PersistenceMapper.Guid(id)); }
    public async Task ReactivateAsync(Guid id,CancellationToken ct=default) { var db=await database.GetConnectionAsync(ct); await db.ExecuteAsync("UPDATE materials SET is_active=1 WHERE id=?",PersistenceMapper.Guid(id)); }
    public Task<IReadOnlyList<Material>> GetProjectMaterialsAsync(Guid projectId,CancellationToken ct=default) => QueryAsync($"SELECT m.{Columns.Replace(",",",m.")} FROM materials m INNER JOIN project_materials pm ON pm.material_id=m.id WHERE pm.project_id=? ORDER BY pm.sort_order,m.name COLLATE NOCASE,m.id",[PersistenceMapper.Guid(projectId)],ct);
    public async Task AddToProjectAsync(ProjectMaterial v,CancellationToken ct=default) { var db=await database.GetConnectionAsync(ct); await db.ExecuteAsync("INSERT INTO project_materials(project_id,material_id,alias,sort_order) VALUES(?,?,?,?)",PersistenceMapper.Guid(v.ProjectId),PersistenceMapper.Guid(v.MaterialId),v.Alias,v.SortOrder); }
    public async Task RemoveFromProjectAsync(Guid projectId,Guid materialId,CancellationToken ct=default) { var db=await database.GetConnectionAsync(ct); await db.ExecuteAsync("DELETE FROM project_materials WHERE project_id=? AND material_id=?",PersistenceMapper.Guid(projectId),PersistenceMapper.Guid(materialId)); }
    private static string EscapeLike(string v)=>v.Replace("\\","\\\\").Replace("%","\\%").Replace("_","\\_");
}
