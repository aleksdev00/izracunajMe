namespace FurnitureCuttingAssistant.Core.Domain.Entities;

public class ProjectMaterial
{
    public Guid ProjectId { get; set; }
    public Guid MaterialId { get; set; }
    public string? Alias { get; set; }
    public int SortOrder { get; set; }
}
