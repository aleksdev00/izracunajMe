using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Entities;
using SQLite;

namespace FurnitureCuttingAssistant.Data.Repositories;

public sealed class PartRepository(IDatabaseService database) : IPartRepository
{
    private const string PartColumns="id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,note,value_origin,is_manually_modified,sort_order,created_at,updated_at";
    private const string AssignmentColumns="id,part_id,side,edge_band_id,created_at,updated_at";
    public async Task<IReadOnlyList<Part>> GetByElementIdAsync(Guid elementId,CancellationToken ct=default)
    {
        var db=await database.GetConnectionAsync(ct);
        var rows=await db.QueryAsync<PartRow>($"SELECT {PartColumns} FROM parts WHERE furniture_element_id=? ORDER BY sort_order,id",PersistenceMapper.Guid(elementId));
        return await MapWithAssignmentsAsync(db,rows,ct);
    }
    public async Task<Part?> GetByIdAsync(Guid id,CancellationToken ct=default)
    {
        var db=await database.GetConnectionAsync(ct);
        var rows=await db.QueryAsync<PartRow>($"SELECT {PartColumns} FROM parts WHERE id=?",PersistenceMapper.Guid(id));
        if(rows.Count==0)return null;
        var assignments=await GetAssignmentsAsync(db,id,ct);
        return PersistenceMapper.Part(rows[0],assignments);
    }
    public async Task AddAsync(Part v,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();
        await database.RunInTransactionAsync(tx=>{InsertPart(tx,v);foreach(var a in v.EdgeBandAssignments)InsertAssignment(tx,a);},ct);
    }
    public async Task UpdateAsync(Part v,CancellationToken ct=default)
    {
        ct.ThrowIfCancellationRequested();
        await database.RunInTransactionAsync(tx=>{
            tx.Execute("UPDATE parts SET furniture_element_id=?,name=?,quantity=?,length_mm=?,width_mm=?,material_id=?,note=?,value_origin=?,is_manually_modified=?,sort_order=?,updated_at=? WHERE id=?",PersistenceMapper.Guid(v.FurnitureElementId),v.Name,v.Quantity,v.Length,v.Width,PersistenceMapper.Guid(v.MaterialId),v.Note,PersistenceMapper.Origin(v.ValueOrigin),v.IsManuallyModified?1:0,v.SortOrder,PersistenceMapper.Time(v.UpdatedAt),PersistenceMapper.Guid(v.Id));
            tx.Execute("DELETE FROM edge_band_assignments WHERE part_id=?",PersistenceMapper.Guid(v.Id));
            foreach(var a in v.EdgeBandAssignments)InsertAssignment(tx,a);
        },ct);
    }
    public async Task DeleteAsync(Guid id,CancellationToken ct=default){var db=await database.GetConnectionAsync(ct);await db.ExecuteAsync("DELETE FROM parts WHERE id=?",PersistenceMapper.Guid(id));}
    public async Task<Part> DuplicateAsync(Guid id,Guid newId,string name,int sortOrder=0,CancellationToken ct=default)
    {
        Part? duplicate=null;
        await database.RunInTransactionAsync(tx=>{
            var row=tx.Query<PartRow>($"SELECT {PartColumns} FROM parts WHERE id=?",PersistenceMapper.Guid(id)).FirstOrDefault() ?? throw new InvalidOperationException($"Part '{id:D}' was not found.");
            var sourceAssignments=tx.Query<EdgeAssignmentRow>($"SELECT {AssignmentColumns} FROM edge_band_assignments WHERE part_id=? ORDER BY side,id",PersistenceMapper.Guid(id));
            var now=DateTimeOffset.UtcNow;
            duplicate=PersistenceMapper.Part(row,sourceAssignments.Select(PersistenceMapper.Assignment).ToList());
            duplicate.Id=newId; duplicate.Name=name; duplicate.SortOrder=sortOrder; duplicate.CreatedAt=now; duplicate.UpdatedAt=now;
            duplicate.EdgeBandAssignments=duplicate.EdgeBandAssignments.Select(a=>new EdgeBandAssignment{Id=Guid.NewGuid(),PartId=newId,Side=a.Side,EdgeBandId=a.EdgeBandId,CreatedAt=now,UpdatedAt=now}).ToList();
            InsertPart(tx,duplicate);
            foreach(var a in duplicate.EdgeBandAssignments)InsertAssignment(tx,a);
        },ct);
        return duplicate!;
    }
    public async Task<IReadOnlyList<EdgeBandAssignment>> GetEdgeAssignmentsAsync(Guid partId,CancellationToken ct=default){var db=await database.GetConnectionAsync(ct);return await GetAssignmentsAsync(db,partId,ct);}
    public async Task SetEdgeBandAsync(Guid partId,EdgeSide side,Guid edgeBandId,CancellationToken ct=default)
    {
        var db=await database.GetConnectionAsync(ct);var now=PersistenceMapper.Time(DateTimeOffset.UtcNow);
        await db.ExecuteAsync("INSERT INTO edge_band_assignments(id,part_id,side,edge_band_id,created_at,updated_at) VALUES(?,?,?,?,?,?) ON CONFLICT(part_id,side) DO UPDATE SET edge_band_id=excluded.edge_band_id,updated_at=excluded.updated_at",PersistenceMapper.Guid(Guid.NewGuid()),PersistenceMapper.Guid(partId),PersistenceMapper.Side(side),PersistenceMapper.Guid(edgeBandId),now,now);
    }
    public async Task RemoveEdgeBandAsync(Guid partId,EdgeSide side,CancellationToken ct=default){var db=await database.GetConnectionAsync(ct);await db.ExecuteAsync("DELETE FROM edge_band_assignments WHERE part_id=? AND side=?",PersistenceMapper.Guid(partId),PersistenceMapper.Side(side));}
    private static void InsertPart(SQLiteConnection tx,Part v)=>tx.Execute("INSERT INTO parts(id,furniture_element_id,name,quantity,length_mm,width_mm,material_id,note,value_origin,is_manually_modified,sort_order,created_at,updated_at) VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?)",PersistenceMapper.Guid(v.Id),PersistenceMapper.Guid(v.FurnitureElementId),v.Name,v.Quantity,v.Length,v.Width,PersistenceMapper.Guid(v.MaterialId),v.Note,PersistenceMapper.Origin(v.ValueOrigin),v.IsManuallyModified?1:0,v.SortOrder,PersistenceMapper.Time(v.CreatedAt),PersistenceMapper.Time(v.UpdatedAt));
    private static void InsertAssignment(SQLiteConnection tx,EdgeBandAssignment a)=>tx.Execute("INSERT INTO edge_band_assignments(id,part_id,side,edge_band_id,created_at,updated_at) VALUES(?,?,?,?,?,?)",PersistenceMapper.Guid(a.Id),PersistenceMapper.Guid(a.PartId),PersistenceMapper.Side(a.Side),PersistenceMapper.Guid(a.EdgeBandId),PersistenceMapper.Time(a.CreatedAt),PersistenceMapper.Time(a.UpdatedAt));
    private static async Task<List<EdgeBandAssignment>> GetAssignmentsAsync(SQLiteAsyncConnection db,Guid partId,CancellationToken ct){ct.ThrowIfCancellationRequested();var rows=await db.QueryAsync<EdgeAssignmentRow>($"SELECT {AssignmentColumns} FROM edge_band_assignments WHERE part_id=? ORDER BY CASE side WHEN 'top' THEN 0 WHEN 'right' THEN 1 WHEN 'bottom' THEN 2 ELSE 3 END,id",PersistenceMapper.Guid(partId));return rows.Select(PersistenceMapper.Assignment).ToList();}
    private static async Task<IReadOnlyList<Part>> MapWithAssignmentsAsync(SQLiteAsyncConnection db,List<PartRow> rows,CancellationToken ct){var result=new List<Part>(rows.Count);foreach(var row in rows){var id=PersistenceMapper.Guid(row.Id,"parts.id");result.Add(PersistenceMapper.Part(row,await GetAssignmentsAsync(db,id,ct)));}return result;}
}
