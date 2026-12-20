using DCFormaCalc.Domain.Common;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Kitchen space boundary within a project. Contains room layout, walls, and openings.
/// </summary>
public sealed class Kitchen : BaseEntity, IOwnedEntity
{
    private Kitchen()
    {
    }

    public Kitchen(Guid ownerUserId, Guid projectId, string name, int widthMm, int depthMm, int heightMm)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (projectId == Guid.Empty)
        {
            throw new DomainException("Project ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Kitchen name is required.");
        }

        if (widthMm <= 0 || depthMm <= 0 || heightMm <= 0)
        {
            throw new DomainException("Room dimensions must be positive.");
        }

        OwnerUserId = ownerUserId;
        ProjectId = projectId;
        Name = name.Trim();
        WidthMm = widthMm;
        DepthMm = depthMm;
        HeightMm = heightMm;
        PlinthHeightMm = 100;
        WorktopThicknessMm = 38;
        WorktopOverhangMm = 20;
        Walls = [];
        Openings = [];
    }

    public Guid OwnerUserId { get; private set; }

    public Guid ProjectId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Room width (X-axis) in millimeters.
    /// </summary>
    public int WidthMm { get; private set; }

    /// <summary>
    /// Room depth (Y-axis) in millimeters.
    /// </summary>
    public int DepthMm { get; private set; }

    /// <summary>
    /// Room height (Z-axis) in millimeters.
    /// </summary>
    public int HeightMm { get; private set; }

    /// <summary>
    /// Plinth/kickboard height in millimeters.
    /// </summary>
    public int PlinthHeightMm { get; private set; } = 100;

    /// <summary>
    /// Worktop thickness in millimeters.
    /// </summary>
    public int WorktopThicknessMm { get; private set; } = 38;

    /// <summary>
    /// Worktop overhang in millimeters.
    /// </summary>
    public int WorktopOverhangMm { get; private set; } = 20;

    /// <summary>
    /// Wall segments defining the room perimeter (for non-rectangular rooms).
    /// Empty for simple rectangular rooms.
    /// </summary>
    public IReadOnlyList<WallSegment> Walls { get; private set; } = [];

    /// <summary>
    /// Openings in walls (doors, windows, appliance spaces).
    /// </summary>
    public IReadOnlyList<WallOpening> Openings { get; private set; } = [];

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;

    /// <summary>
    /// Updates the room dimensions.
    /// </summary>
    public void UpdateDimensions(int widthMm, int depthMm, int heightMm)
    {
        if (widthMm <= 0 || depthMm <= 0 || heightMm <= 0)
        {
            throw new DomainException("Room dimensions must be positive.");
        }

        WidthMm = widthMm;
        DepthMm = depthMm;
        HeightMm = heightMm;
    }

    /// <summary>
    /// Updates the room name.
    /// </summary>
    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Kitchen name is required.");
        }
        Name = name.Trim();
    }

    /// <summary>
    /// Replaces the wall layout (for polygonal rooms).
    /// </summary>
    public void SetWalls(IReadOnlyList<WallSegment> walls)
    {
        Walls = walls ?? [];
    }

    /// <summary>
    /// Replaces all openings.
    /// </summary>
    public void SetOpenings(IReadOnlyList<WallOpening> openings)
    {
        Openings = openings ?? [];
    }

    /// <summary>
    /// Adds a single opening.
    /// </summary>
    public void AddOpening(WallOpening opening)
    {
        var list = Openings.ToList();
        list.Add(opening);
        Openings = list;
    }

    /// <summary>
    /// Removes an opening by ID.
    /// </summary>
    public void RemoveOpening(Guid openingId)
    {
        var list = Openings.Where(o => o.Id != openingId).ToList();
        Openings = list;
    }

    /// <summary>
    /// Validates that all openings are within wall boundaries.
    /// </summary>
    public bool ValidateOpenings()
    {
        if (Walls.Count == 0)
        {
            // Simple rectangular room - validate against bounds
            return Openings.All(o =>
                o.PositionMm >= 0 &&
                o.PositionMm + o.WidthMm <= (o.WallIndex switch
                {
                    0 or 2 => WidthMm, // Front/back walls use width
                    1 or 3 => DepthMm, // Side walls use depth
                    _ => 0
                }));
        }

        // Polygonal room - validate against wall segments
        return Openings.All(o =>
        {
            if (o.WallIndex < 0 || o.WallIndex >= Walls.Count) return false;
            var wall = Walls[o.WallIndex];
            return o.PositionMm >= 0 && o.PositionMm + o.WidthMm <= wall.LengthMm;
        });
    }
}

/// <summary>
/// Represents a single wall segment in a polygonal room.
/// </summary>
public sealed record WallSegment(
    Guid Id,
    Point2D Start,
    Point2D End,
    int ThicknessMm)
{
    public int LengthMm => (int)Math.Round(Math.Sqrt(
        Math.Pow(End.X - Start.X, 2) + Math.Pow(End.Y - Start.Y, 2)));
}

/// <summary>
/// Represents an opening in a wall (door, window, appliance cutout).
/// </summary>
public sealed record WallOpening(
    Guid Id,
    OpeningType Type,
    int WallIndex,        // Which wall (0=front, 1=right, 2=back, 3=left for rectangular)
    int PositionMm,       // Distance from wall start in mm
    int WidthMm,          // Opening width in mm
    int HeightMm,         // Opening height in mm
    int HeightFromFloorMm // Bottom of opening from floor in mm
)
{
    public string DisplayName => Type switch
    {
        OpeningType.Door => "Door",
        OpeningType.Window => "Window",
        OpeningType.Appliance => "Appliance",
        _ => "Opening"
    };
}

/// <summary>
/// 2D point for wall geometry.
/// </summary>
public sealed record Point2D(int X, int Y);

/// <summary>
/// Type of wall opening.
/// </summary>
public enum OpeningType
{
    Door = 1,
    Window = 2,
    Appliance = 3
}