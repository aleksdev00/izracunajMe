using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Entities;
using SQLite;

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
    public async Task<FurnitureElement> DuplicateAsync(Guid id, Guid newId, string newName, int sortOrder, CancellationToken ct = default)
    {
        FurnitureElement? duplicate = null;
        await database.RunInTransactionAsync(tx =>
        {
            var source = tx.Query<ElementRow>($"SELECT {Columns} FROM furniture_elements WHERE id=?", PersistenceMapper.Guid(id)).FirstOrDefault()
                ?? throw new InvalidOperationException($"Element '{id:D}' was not found.");
            var now = DateTimeOffset.UtcNow;
            duplicate = PersistenceMapper.Element(source);
            duplicate.Id = newId; duplicate.Name = newName; duplicate.SortOrder = sortOrder;
            duplicate.CreatedAt = duplicate.UpdatedAt = now; duplicate.Parts = [];
            tx.Execute("INSERT INTO furniture_elements(id,project_id,name,width_mm,height_mm,depth_mm,note,sort_order,created_at,updated_at) VALUES(?,?,?,?,?,?,?,?,?,?)", PersistenceMapper.Guid(newId), PersistenceMapper.Guid(duplicate.ProjectId), duplicate.Name, duplicate.Width, duplicate.Height, duplicate.Depth, duplicate.Note, duplicate.SortOrder, PersistenceMapper.Time(now), PersistenceMapper.Time(now));

            var parts = tx.Query<PartRow>("SELECT id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,note,value_origin,is_manually_modified,sort_order,created_at,updated_at FROM parts WHERE furniture_element_id=? ORDER BY sort_order,id", PersistenceMapper.Guid(id));
            foreach (var partRow in parts)
            {
                var sourcePartId = PersistenceMapper.Guid(partRow.Id, "parts.id");
                var part = PersistenceMapper.Part(partRow, []);
                part.Id = Guid.NewGuid(); part.FurnitureElementId = newId; part.CreatedAt = part.UpdatedAt = now;
                tx.Execute("INSERT INTO parts(id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,note,value_origin,is_manually_modified,sort_order,created_at,updated_at) VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?)", PersistenceMapper.Guid(part.Id), PersistenceMapper.Guid(newId), part.Name, part.Quantity, part.Length, part.Width, PersistenceMapper.Guid(part.MaterialId), part.Note, PersistenceMapper.Origin(part.ValueOrigin), part.IsManuallyModified ? 1 : 0, part.SortOrder, PersistenceMapper.Time(now), PersistenceMapper.Time(now));
                var assignments = tx.Query<EdgeAssignmentRow>("SELECT id,part_id,side,edge_band_id,created_at,updated_at FROM edge_band_assignments WHERE part_id=? ORDER BY side,id", PersistenceMapper.Guid(sourcePartId));
                foreach (var row in assignments)
                {
                    var assignment = PersistenceMapper.Assignment(row);
                    assignment.Id = Guid.NewGuid(); assignment.PartId = part.Id; assignment.CreatedAt = assignment.UpdatedAt = now;
                    tx.Execute("INSERT INTO edge_band_assignments(id,part_id,side,edge_band_id,created_at,updated_at) VALUES(?,?,?,?,?,?)", PersistenceMapper.Guid(assignment.Id), PersistenceMapper.Guid(part.Id), PersistenceMapper.Side(assignment.Side), PersistenceMapper.Guid(assignment.EdgeBandId), PersistenceMapper.Time(now), PersistenceMapper.Time(now));
                    part.EdgeBandAssignments.Add(assignment);
                }
                duplicate.Parts.Add(part);
            }
        }, ct);
        return duplicate!;
    }
    public async Task DeleteAsync(Guid id, CancellationToken ct = default) { var db = await database.GetConnectionAsync(ct); await db.ExecuteAsync("DELETE FROM furniture_elements WHERE id=?", PersistenceMapper.Guid(id)); }
}
