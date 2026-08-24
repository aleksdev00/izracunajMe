using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Data.Database;
using SQLite;

namespace FurnitureCuttingAssistant.Data.Repositories;

public sealed class FinalPartsListRepository(IDatabaseService database) : IFinalPartsListRepository
{
    public async Task<FinalPartsListSource?> GetSourceAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var connection = await database.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<FinalListRow>("""
            SELECT p.id AS project_id, p.name AS project_name, p.note AS project_note, p.is_archived AS project_is_archived,
                   e.id AS element_id, e.name AS element_name, e.sort_order AS element_sort_order,
                   e.created_at AS element_created_at,
                   pt.id AS part_id, pt.name AS part_name, pt.quantity AS part_quantity,
                   pt.length_mm AS part_length, pt.width_mm AS part_width,
                   pt.material_id AS material_id, pt.sort_order AS part_sort_order,
                   pt.created_at AS part_created_at,
                   m.name AS material_name, m.code AS material_code, m.type AS material_type,
                   m.thickness_mm AS material_thickness, m.is_active AS material_is_active,
                   a.id AS assignment_id, a.side AS assignment_side, a.edge_band_id AS edge_band_id,
                   b.name AS edge_band_name, b.code AS edge_band_code, b.type AS edge_band_type,
                   b.thickness_mm AS edge_band_thickness, b.is_active AS edge_band_is_active
            FROM projects p
            LEFT JOIN furniture_elements e ON e.project_id = p.id
            LEFT JOIN parts pt ON pt.furniture_element_id = e.id
            LEFT JOIN materials m ON m.id = pt.material_id
            LEFT JOIN edge_band_assignments a ON a.part_id = pt.id
            LEFT JOIN edge_bands b ON b.id = a.edge_band_id
            WHERE p.id = ?
            ORDER BY e.sort_order, e.created_at, e.name COLLATE NOCASE,
                     pt.sort_order, pt.created_at, pt.name COLLATE NOCASE,
                     pt.length_mm, pt.width_mm, pt.quantity,
                     CASE a.side WHEN 'top' THEN 0 WHEN 'right' THEN 1 WHEN 'bottom' THEN 2 WHEN 'left' THEN 3 ELSE 4 END
            """, PersistenceMapper.Guid(projectId)).ConfigureAwait(false);

        if (rows.Count == 0) return null;
        var sources = new List<FinalPartSource>();
        foreach (var partRows in rows.Where(x => x.PartId is not null).GroupBy(x => x.PartId!))
        {
            var row = partRows.First();
            var partId = PersistenceMapper.Guid(row.PartId!, "parts.id");
            var materialId = PersistenceMapper.Guid(row.MaterialId!, "parts.material_id");
            var element = new FurnitureElement
            {
                Id = PersistenceMapper.Guid(row.ElementId!, "furniture_elements.id"),
                ProjectId = projectId,
                Name = row.ElementName!,
                SortOrder = row.ElementSortOrder,
                CreatedAt = PersistenceMapper.Time(row.ElementCreatedAt!, "furniture_elements.created_at")
            };
            var part = new Part
            {
                Id = partId,
                FurnitureElementId = element.Id,
                Name = row.PartName!,
                Quantity = row.PartQuantity,
                Length = row.PartLength,
                Width = row.PartWidth,
                MaterialId = materialId,
                SortOrder = row.PartSortOrder,
                CreatedAt = PersistenceMapper.Time(row.PartCreatedAt!, "parts.created_at")
            };
            Material? material = row.MaterialName is null ? null : new Material
            {
                Id = materialId,
                Name = row.MaterialName,
                Code = row.MaterialCode,
                Type = PersistenceMapper.MaterialType(row.MaterialType!),
                Thickness = row.MaterialThickness!.Value,
                IsActive = PersistenceMapper.Bool(row.MaterialIsActive!.Value, "materials.is_active")
            };
            var edges = partRows.Where(x => x.AssignmentId is not null).Select(edgeRow =>
            {
                var edgeBandId = PersistenceMapper.Guid(edgeRow.EdgeBandId!, "edge_band_assignments.edge_band_id");
                var assignment = new EdgeBandAssignment
                {
                    Id = PersistenceMapper.Guid(edgeRow.AssignmentId!, "edge_band_assignments.id"),
                    PartId = partId,
                    Side = PersistenceMapper.Side(edgeRow.AssignmentSide!),
                    EdgeBandId = edgeBandId
                };
                EdgeBand? edgeBand = edgeRow.EdgeBandName is null ? null : new EdgeBand
                {
                    Id = edgeBandId,
                    Name = edgeRow.EdgeBandName,
                    Code = edgeRow.EdgeBandCode,
                    Type = PersistenceMapper.EdgeBandType(edgeRow.EdgeBandType!),
                    Thickness = edgeRow.EdgeBandThickness!.Value,
                    IsActive = PersistenceMapper.Bool(edgeRow.EdgeBandIsActive!.Value, "edge_bands.is_active")
                };
                return new FinalEdgeBandSource(assignment, edgeBand);
            }).ToArray();
            sources.Add(new FinalPartSource(element, part, material, edges));
        }

        var projectElements = rows.Where(x => x.ElementId is not null)
            .GroupBy(x => x.ElementId!)
            .Select(group =>
            {
                var row = group.First();
                return new FurnitureElement
                {
                    Id = PersistenceMapper.Guid(row.ElementId!, "furniture_elements.id"),
                    ProjectId = projectId,
                    Name = row.ElementName!,
                    SortOrder = row.ElementSortOrder,
                    CreatedAt = PersistenceMapper.Time(row.ElementCreatedAt!, "furniture_elements.created_at")
                };
            }).ToArray();
        return new FinalPartsListSource(projectId, rows[0].ProjectName, projectElements.Length, sources,
            rows[0].ProjectNote, PersistenceMapper.Bool(rows[0].ProjectIsArchived, "projects.is_archived"), projectElements);
    }

    private sealed class FinalListRow
    {
        [Column("project_name")] public string ProjectName { get; set; } = string.Empty;
        [Column("project_note")] public string? ProjectNote { get; set; }
        [Column("project_is_archived")] public int ProjectIsArchived { get; set; }
        [Column("element_id")] public string? ElementId { get; set; }
        [Column("element_name")] public string? ElementName { get; set; }
        [Column("element_sort_order")] public int ElementSortOrder { get; set; }
        [Column("element_created_at")] public string? ElementCreatedAt { get; set; }
        [Column("part_id")] public string? PartId { get; set; }
        [Column("part_name")] public string? PartName { get; set; }
        [Column("part_quantity")] public int PartQuantity { get; set; }
        [Column("part_length")] public decimal PartLength { get; set; }
        [Column("part_width")] public decimal PartWidth { get; set; }
        [Column("material_id")] public string? MaterialId { get; set; }
        [Column("part_sort_order")] public int PartSortOrder { get; set; }
        [Column("part_created_at")] public string? PartCreatedAt { get; set; }
        [Column("material_name")] public string? MaterialName { get; set; }
        [Column("material_code")] public string? MaterialCode { get; set; }
        [Column("material_type")] public string? MaterialType { get; set; }
        [Column("material_thickness")] public decimal? MaterialThickness { get; set; }
        [Column("material_is_active")] public int? MaterialIsActive { get; set; }
        [Column("assignment_id")] public string? AssignmentId { get; set; }
        [Column("assignment_side")] public string? AssignmentSide { get; set; }
        [Column("edge_band_id")] public string? EdgeBandId { get; set; }
        [Column("edge_band_name")] public string? EdgeBandName { get; set; }
        [Column("edge_band_code")] public string? EdgeBandCode { get; set; }
        [Column("edge_band_type")] public string? EdgeBandType { get; set; }
        [Column("edge_band_thickness")] public decimal? EdgeBandThickness { get; set; }
        [Column("edge_band_is_active")] public int? EdgeBandIsActive { get; set; }
    }
}
