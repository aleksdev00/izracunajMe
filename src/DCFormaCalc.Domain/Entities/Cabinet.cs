using DCFormaCalc.Domain.Common;
using System.Text.Json.Serialization;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Cabinet unit boundary within a kitchen. Parametric dimensions and construction rules driven by generator.
/// </summary>
public sealed class Cabinet : BaseEntity, IOwnedEntity
{
    private readonly List<CabinetComponent> _components = [];

    private Cabinet()
    {
    }

    public Cabinet(Guid ownerUserId, Guid kitchenId, string name, CabinetType type, CabinetConfiguration configuration, int positionX, int positionY, int rotationDegrees)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (kitchenId == Guid.Empty)
        {
            throw new DomainException("Kitchen ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Cabinet name is required.");
        }

        if (positionX < 0 || positionY < 0)
        {
            throw new DomainException("Cabinet position cannot be negative.");
        }

        if (rotationDegrees is not (0 or 90 or 180 or 270))
        {
            throw new DomainException("Rotation must be 0, 90, 180, or 270 degrees.");
        }

        OwnerUserId = ownerUserId;
        KitchenId = kitchenId;
        Name = name.Trim();
        Type = type;
        Configuration = configuration;
        PositionX = positionX;
        PositionY = positionY;
        RotationDegrees = rotationDegrees;
    }

    public Guid OwnerUserId { get; private set; }

    public Guid KitchenId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public CabinetType Type { get; private set; }

    public CabinetConfiguration Configuration { get; private set; } = null!;

    public int PositionX { get; private set; }

    public int PositionY { get; private set; }

    public int RotationDegrees { get; private set; }

    public IReadOnlyList<CabinetComponent> Components => _components.AsReadOnly();

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;

    public void UpdateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Cabinet name is required.");
        }
        Name = name.Trim();
    }

    public void UpdateConfiguration(CabinetConfiguration configuration)
    {
        Configuration = configuration;
    }

    public void MoveTo(int positionX, int positionY)
    {
        if (positionX < 0 || positionY < 0)
        {
            throw new DomainException("Cabinet position cannot be negative.");
        }
        PositionX = positionX;
        PositionY = positionY;
    }

    public void Rotate(int rotationDegrees)
    {
        if (rotationDegrees is not (0 or 90 or 180 or 270))
        {
            throw new DomainException("Rotation must be 0, 90, 180, or 270 degrees.");
        }
        RotationDegrees = rotationDegrees;
    }

    public void AddComponent(CabinetComponent component)
    {
        if (component == null)
        {
            throw new ArgumentNullException(nameof(component));
        }
        if (component.CabinetId != Id)
        {
            throw new DomainException("Component must belong to this cabinet.");
        }
        _components.Add(component);
    }

    public void ClearComponents()
    {
        _components.Clear();
    }
}

/// <summary>
/// Type of cabinet.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CabinetType
{
    Base = 1,
    Wall = 2,
    Tall = 3,
    Corner = 4
}

/// <summary>
/// Cabinet configuration parameters for parametric generation.
/// </summary>
public sealed record CabinetConfiguration(
    int WidthMm,
    int HeightMm,
    int DepthMm,
    int DoorCount,
    int DrawerCount,
    int[] DrawerHeightsMm,  // Heights for each drawer from top to bottom
    int ShelfCount,
    HingeSide HingeSide,
    bool HasToeKick,
    int ToeKickHeightMm,
    int ToeKickDepthMm,
    bool HasBackPanel,
    string? MaterialCode,
    Guid? BoardSpecificationId);

/// <summary>
/// Hinge side for doors.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HingeSide
{
    Left = 1,
    Right = 2,
    Both = 3  // For double doors
}

/// <summary>
/// Cabinet component type for cut list generation.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ComponentType
{
    SideLeft = 1,
    SideRight = 2,
    Bottom = 3,
    Top = 4,
    Back = 5,
    Shelf = 6,
    Door = 7,
    DrawerFront = 8,
    DrawerSideLeft = 9,
    DrawerSideRight = 10,
    DrawerBottom = 11,
    DrawerBack = 12,
    ToeKick = 13,
    Filler = 14
}