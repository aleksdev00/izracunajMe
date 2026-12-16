using DCFormaCalc.Domain.Common;
using System.Text.Json.Serialization;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// Construction rule set owned by a user account. Contains joinery formulas, hole patterns, and manufacturing parameters.
/// </summary>
public sealed class ConstructionRule : BaseEntity, IOwnedEntity
{
    private ConstructionRule()
    {
    }

    public ConstructionRule(Guid ownerUserId, string name, string? description = null)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("Construction rule name is required.");
        }

        OwnerUserId = ownerUserId;
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        SetDefaults();
    }

    public Guid OwnerUserId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    // Joinery settings
    public JoineryType PrimaryJoinery { get; private set; } = JoineryType.DowelCam;
    public JoineryType SecondaryJoinery { get; private set; } = JoineryType.None;
    public GlueType GlueType { get; private set; } = GlueType.PVA;

    // System 32 / hole pattern settings
    public int HoleSystemMm { get; private set; } = 32;
    public int HoleDiameterMm { get; private set; } = 5;
    public int HoleDepthMm { get; private set; } = 12;
    public int FirstHoleFromTopMm { get; private set; } = 37;
    public int FirstHoleFromBottomMm { get; private set; } = 37;
    public int RowSpacingMm { get; private set; } = 32;

    // Clearances
    public int DoorGapMm { get; private set; } = 2;
    public int DrawerGapMm { get; private set; } = 2;
    public int HingeClearanceMm { get; private set; } = 3;
    public int FillerWidthMm { get; private set; } = 50;
    public int ToeKickHeightMm { get; private set; } = 100;
    public int ToeKickDepthMm { get; private set; } = 50;

    // Material defaults
    public int DefaultBoardThicknessMm { get; private set; } = 18;
    public int BackPanelThicknessMm { get; private set; } = 3;
    public int EdgeBandThicknessMm { get; private set; } = 1;

    // Hardware
    public HingeType DefaultHingeType { get; private set; } = HingeType.Concealed110;
    public DrawerSlideType DefaultDrawerSlideType { get; private set; } = DrawerSlideType.Undermount;
    public ShelfPinType DefaultShelfPinType { get; private set; } = ShelfPinType.Metal;

    // Naming
    public string ProjectPrefix { get; private set; } = "PRJ";
    public string CabinetCodeFormat { get; private set; } = "{type}{width}x{height}";
    public string ComponentCodeFormat { get; private set; } = "{cabinet}-{componentType}{index:D2}";

    // Export
    public int JsonSchemaVersion { get; private set; } = 1;

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;

    public void UpdateJoinery(JoineryType primary, JoineryType secondary, GlueType glue)
    {
        PrimaryJoinery = primary;
        SecondaryJoinery = secondary;
        GlueType = glue;
    }

    public void UpdateHolePattern(int systemMm, int diameterMm, int depthMm, int firstFromTop, int firstFromBottom, int rowSpacing)
    {
        if (systemMm <= 0 || diameterMm <= 0 || depthMm <= 0)
        {
            throw new DomainException("Hole pattern dimensions must be positive.");
        }
        HoleSystemMm = systemMm;
        HoleDiameterMm = diameterMm;
        HoleDepthMm = depthMm;
        FirstHoleFromTopMm = firstFromTop;
        FirstHoleFromBottomMm = firstFromBottom;
        RowSpacingMm = rowSpacing;
    }

    public void UpdateClearances(int doorGap, int drawerGap, int hingeClearance, int fillerWidth, int toeKickHeight, int toeKickDepth)
    {
        DoorGapMm = doorGap;
        DrawerGapMm = drawerGap;
        HingeClearanceMm = hingeClearance;
        FillerWidthMm = fillerWidth;
        ToeKickHeightMm = toeKickHeight;
        ToeKickDepthMm = toeKickDepth;
    }

    public void UpdateMaterialDefaults(int boardThickness, int backPanelThickness, int edgeBandThickness)
    {
        DefaultBoardThicknessMm = boardThickness;
        BackPanelThicknessMm = backPanelThickness;
        EdgeBandThicknessMm = edgeBandThickness;
    }

    public void UpdateHardware(HingeType hinge, DrawerSlideType drawerSlide, ShelfPinType shelfPin)
    {
        DefaultHingeType = hinge;
        DefaultDrawerSlideType = drawerSlide;
        DefaultShelfPinType = shelfPin;
    }

    public void UpdateNaming(string projectPrefix, string cabinetCode, string componentCode)
    {
        ProjectPrefix = projectPrefix;
        CabinetCodeFormat = cabinetCode;
        ComponentCodeFormat = componentCode;
    }

    private void SetDefaults()
    {
        // Defaults already set in property initializers
    }
}

/// <summary>
/// Type of joinery method.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum JoineryType
{
    None = 0,
    DowelCam = 1,       // Dowels + cam locks (System 32)
    Confirmat = 2,      // Confirmat screws
    PocketHole = 3,     // Pocket hole screws
    Biscuit = 4,        // Biscuit joints
    Domino = 5,         // Domino (Festool)
    Dado = 6,           // Dado/groove joints
    MortiseTenon = 7    // Mortise and tenon
}

/// <summary>
/// Type of glue.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GlueType
{
    PVA = 1,        // Polyvinyl acetate (white/yellow glue)
    PU = 2,         // Polyurethane
    Epoxy = 3,      // Epoxy resin
    Hide = 4        // Hide glue (traditional)
}

/// <summary>
/// Hinge type.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum HingeType
{
    Concealed110 = 1,  // 110° concealed hinge
    Concealed165 = 2,  // 165° concealed hinge
    FaceFrame = 3,     // Face frame hinge
    Piano = 4,         // Continuous/piano hinge
    Butt = 5           // Butt hinge
}

/// <summary>
/// Drawer slide type.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum DrawerSlideType
{
    Undermount = 1,      // Undermount full extension
    Sidemount = 2,       // Side mount
    PushToOpen = 3,      // Push-to-open undermount
    SoftClose = 4        // Soft-close undermount
}

/// <summary>
/// Shelf pin type.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ShelfPinType
{
    Metal = 1,
    Plastic = 2,
    Wood = 3
}