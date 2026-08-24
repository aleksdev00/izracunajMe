using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Domain.Entities;

public class Part
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid FurnitureElementId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; } = 1;
    // Current persisted Part dimensions are legacy/current workshop dimensions. Their semantic
    // classification as finished or cut dimensions has not yet been migrated.
    public decimal Length { get; set; }
    public decimal Width { get; set; }
    public Guid MaterialId { get; set; }
    public string? Note { get; set; }
    public PartValueOrigin ValueOrigin { get; set; } = PartValueOrigin.Manual;
    public bool IsManuallyModified { get; set; }
    public int SortOrder { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public List<EdgeBandAssignment> EdgeBandAssignments { get; set; } = [];
}
