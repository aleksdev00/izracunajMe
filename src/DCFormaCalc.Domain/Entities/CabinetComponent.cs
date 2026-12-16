using DCFormaCalc.Domain.Common;
using System.Text.Json.Serialization;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Individual manufacturing part belonging to a cabinet. Contains full cut-list geometry and machining instructions.
/// </summary>
public sealed class CabinetComponent : BaseEntity, IOwnedEntity
{
    private CabinetComponent()
    {
    }

    public CabinetComponent(
        Guid ownerUserId,
        Guid cabinetId,
        string name,
        ComponentType type,
        int widthMm,
        int heightMm,
        int depthMm,
        int quantity,
        Guid materialId,
        Guid boardSpecificationId,
        MachiningInstructions machining,
        string grainDirection)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (cabinetId == Guid.Empty)
        {
            throw new DomainException("Cabinet ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Component name is required.");
        }

        if (widthMm <= 0 || heightMm <= 0 || depthMm <= 0)
        {
            throw new DomainException("Component dimensions must be positive.");
        }

        if (quantity <= 0)
        {
            throw new DomainException("Quantity must be positive.");
        }

        if (materialId == Guid.Empty)
        {
            throw new DomainException("Material ID cannot be empty.");
        }

        if (boardSpecificationId == Guid.Empty)
        {
            throw new DomainException("Board specification ID cannot be empty.");
        }

        if (grainDirection != "width" && grainDirection != "height")
        {
            throw new DomainException("Grain direction must be 'width' or 'height'.");
        }

        OwnerUserId = ownerUserId;
        CabinetId = cabinetId;
        Name = name.Trim();
        Type = type;
        WidthMm = widthMm;
        HeightMm = heightMm;
        DepthMm = depthMm;
        Quantity = quantity;
        MaterialId = materialId;
        BoardSpecificationId = boardSpecificationId;
        Machining = machining;
        GrainDirection = grainDirection;
    }

    public Guid OwnerUserId { get; private set; }

    public Guid CabinetId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public ComponentType Type { get; private set; }

    public int WidthMm { get; private set; }

    public int HeightMm { get; private set; }

    public int DepthMm { get; private set; } // Material thickness for panels

    public int Quantity { get; private set; }

    public Guid MaterialId { get; private set; }

    public Guid BoardSpecificationId { get; private set; }

    public MachiningInstructions Machining { get; private set; } = null!;

    public string GrainDirection { get; private set; } = "height";

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;
}

/// <summary>
/// Machining instructions for CNC processing.
/// </summary>
public sealed record MachiningInstructions(
    IReadOnlyList<DrillHole> DrillHoles,
    IReadOnlyList<EdgebandingRequirement> Edgebanding,
    IReadOnlyList<DadoCut> DadoCuts,
    IReadOnlyList<Cutout> Cutouts);

/// <summary>
/// Drill hole specification.
/// </summary>
public sealed record DrillHole(
    int X,           // Distance from left edge in mm
    int Y,           // Distance from bottom edge in mm
    int DiameterMm,
    int DepthMm,     // 0 = through hole
    DrillSide Side); // Which face of the panel

/// <summary>
/// Which side of the panel to drill.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DrillSide
{
    Front = 1,
    Back = 2,
    Both = 3
}

/// <summary>
/// Edgebanding requirement for an edge.
/// </summary>
public sealed record EdgebandingRequirement(
    EdgebandingEdge Edge,
    int ThicknessMm,
    string MaterialCode,
    EdgebandingType Type);

/// <summary>
/// Edge of a panel for edgebanding.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EdgebandingEdge
{
    Top = 1,
    Bottom = 2,
    Left = 3,
    Right = 4,
    All = 5
}

/// <summary>
/// Type of edgebanding.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum EdgebandingType
{
    PVC = 1,
    ABS = 2,
    WoodVeneer = 3,
    Melamine = 4,
    Laser = 5
}

/// <summary>
/// Dado/groove cut.
/// </summary>
public sealed record DadoCut(
    int X,           // Start position from left
    int Y,           // Position from bottom
    int WidthMm,     // Width of dado
    int DepthMm,     // Depth of dado
    int LengthMm);   // Length of dado (0 = full width/height)

/// <summary>
/// Cutout (rectangular hole) in panel.
/// </summary>
public sealed record Cutout(
    int X,           // Left position
    int Y,           // Bottom position
    int WidthMm,
    int HeightMm,
    int CornerRadiusMm);