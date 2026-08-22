using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Entities;

namespace FurnitureCuttingAssistant.Data.Repositories;

public sealed class FurnitureElementRepository(IDatabaseService database) : IFurnitureElementRepository
{
    private const string Columns = "id,project_id,name,width_mm,height_mm,depth_mm,note,sort_order,created_at,updated_at";
    public async Task<IReadOnlyList<FurnitureElement>> GetByProjectIdAsync(Guid projectId, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        var rows = await db.QueryAsync<ElementRow>($"SELECT {Columns} FROM furniture_elements WHERE project_id=? ORDER BY sort_order ASC,id ASC", PersistenceMapper.Guid(projectId));
        return rows.Select(PersistenceMapper.Element).ToArray();
    }
    public async Task<FurnitureElement?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        var rows = await db.QueryAsync<ElementRow>($"SELECT {Columns} FROM furniture_elements WHERE id=?", PersistenceMapper.Guid(id));
        return rows.Count == 0 ? null : PersistenceMapper.Element(rows[0]);
    }
    public async Task AddAsync(FurnitureElement v, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        await db.ExecuteAsync("INSERT INTO furniture_elements(id,project_id,name,width_mm,height_mm,depth_mm,note,sort_order,created_at,updated_at) VALUES(?,?,?,?,?,?,?,?,?,?)", PersistenceMapper.Guid(v.Id), PersistenceMapper.Guid(v.ProjectId), v.Name, v.Width, v.Height, v.Depth, v.Note, v.SortOrder, PersistenceMapper.Time(v.CreatedAt), PersistenceMapper.Time(v.UpdatedAt));
    }
    public async Task UpdateAsync(FurnitureElement v, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        await db.ExecuteAsync("UPDATE furniture_elements SET project_id=?,name=?,width_mm=?,height_mm=?,depth_mm=?,note=?,sort_order=?,updated_at=? WHERE id=?", PersistenceMapper.Guid(v.ProjectId), v.Name, v.Width, v.Height, v.Depth, v.Note, v.SortOrder, PersistenceMapper.Time(v.UpdatedAt), PersistenceMapper.Guid(v.Id));
    }
    public async Task DeleteAsync(Guid id, CancellationToken ct = default) { var db = await database.GetConnectionAsync(ct); await db.ExecuteAsync("DELETE FROM furniture_elements WHERE id=?", PersistenceMapper.Guid(id)); }
}
