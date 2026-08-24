using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Entities;

namespace FurnitureCuttingAssistant.Data.Repositories;

public sealed class ProjectRepository(IDatabaseService database) : IProjectRepository
{
    public async Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        var rows = await db.QueryAsync<ProjectRow>("SELECT id,name,note,is_archived,created_at,updated_at FROM projects ORDER BY updated_at DESC, id ASC");
        return rows.Select(PersistenceMapper.Project).ToArray();
    }
    public async Task<IReadOnlyList<Project>> SearchAsync(bool isArchived, string? search, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        var rows = await db.QueryAsync<ProjectRow>("SELECT id,name,note,is_archived,created_at,updated_at FROM projects WHERE is_archived = ? ORDER BY updated_at DESC, id ASC", isArchived ? 1 : 0);
        var query = search?.Trim();
        return rows.Where(row => string.IsNullOrEmpty(query) || row.Name.Contains(query, StringComparison.OrdinalIgnoreCase)).Select(PersistenceMapper.Project).ToArray();
    }
    public async Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        var rows = await db.QueryAsync<ProjectRow>("SELECT id,name,note,is_archived,created_at,updated_at FROM projects WHERE id = ?", PersistenceMapper.Guid(id));
        return rows.Count == 0 ? null : PersistenceMapper.Project(rows[0]);
    }
    public async Task AddAsync(Project value, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        await db.ExecuteAsync("INSERT INTO projects(id,name,note,is_archived,created_at,updated_at) VALUES(?,?,?,?,?,?)", PersistenceMapper.Guid(value.Id), value.Name, value.Note, value.IsArchived ? 1 : 0, PersistenceMapper.Time(value.CreatedAt), PersistenceMapper.Time(value.UpdatedAt));
    }
    public async Task SetArchivedAsync(Guid id, bool isArchived, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        await db.ExecuteAsync("UPDATE projects SET is_archived=? WHERE id=?", isArchived ? 1 : 0, PersistenceMapper.Guid(id));
    }
    public async Task UpdateAsync(Project value, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        await db.ExecuteAsync("UPDATE projects SET name=?,note=?,updated_at=? WHERE id=?", value.Name, value.Note, PersistenceMapper.Time(value.UpdatedAt), PersistenceMapper.Guid(value.Id));
    }
    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var db = await database.GetConnectionAsync(ct);
        await db.ExecuteAsync("DELETE FROM projects WHERE id=?", PersistenceMapper.Guid(id));
    }
}
