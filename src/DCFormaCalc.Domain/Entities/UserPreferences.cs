using DCFormaCalc.Domain.Common;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DCFormaCalc.Domain.Entities;

/// <summary>
/// User-configurable preferences for furniture design standards, units, construction methods, and export formats.
/// Stored as JSONB in PostgreSQL for schema flexibility.
/// </summary>
public sealed class UserPreferences : BaseEntity, IOwnedEntity
{
    private UserPreferences()
    {
    }

    public UserPreferences(Guid ownerUserId)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Owner user ID cannot be empty.");
        }

        OwnerUserId = ownerUserId;
        SetDefaults();
    }

    public Guid OwnerUserId { get; private set; }

    /// <summary>
    /// All preferences stored as a single JSON object for flexibility.
    /// Keys match the PreferenceKeys constants.
    /// </summary>
    public Dictionary<string, object?> Values { get; private set; } = [];

    public bool IsOwnedBy(Guid userId) => userId != Guid.Empty && OwnerUserId == userId;

    /// <summary>
    /// Gets a typed preference value, returning default if not set or type mismatch.
    /// </summary>
    public T Get<T>(string key, T defaultValue)
    {
        if (Values.TryGetValue(key, out var value) && value is not null)
        {
            try
            {
                if (value is JsonElement element)
                {
                    return element.Deserialize<T>(JsonSerializerOptions.Default) ?? defaultValue;
                }
                return (T)Convert.ChangeType(value, typeof(T));
            }
            catch
            {
                return defaultValue;
            }
        }
        return defaultValue;
    }

    /// <summary>
    /// Sets a preference value.
    /// </summary>
    public void Set<T>(string key, T value)
    {
        Values[key] = value!;
    }

    /// <summary>
    /// Sets multiple preferences at once.
    /// </summary>
    public void SetMany(Dictionary<string, object?> values)
    {
        foreach (var kvp in values)
        {
            Values[kvp.Key] = kvp.Value;
        }
    }

    /// <summary>
    /// Resets all preferences to defaults.
    /// </summary>
    public void ResetToDefaults()
    {
        Values.Clear();
        SetDefaults();
    }

    private void SetDefaults()
    {
        SetMany(PreferenceDefaults.DefaultValues);
    }
}

/// <summary>
/// Centralized preference keys for type-safe access.
/// </summary>
public static class PreferenceKeys
{
    // Units
    public const string PrimaryUnit = "units.primary";           // "mm" | "cm"
    public const string DecimalPrecision = "units.decimalPrecision"; // 0-3
    public const string AngleUnit = "units.angle";               // "deg" | "rad"

    // Standards
    public const string ConstructionStandard = "standards.construction"; // "eu" | "us" | "custom"
    public const string HoleSystem = "standards.holeSystem";     // 32, 25, 15, etc.

    // Joinery
    public const string PrimaryJoinery = "joinery.primary";      // "dowel_cam" | "confirmat" | "pocket_hole" | "biscuit" | "domino"
    public const string SecondaryJoinery = "joinery.secondary";
    public const string GlueType = "joinery.glueType";           // "pva" | "pu" | "epoxy" | "hide"

    // Clearances (mm)
    public const string DoorGap = "clearances.doorGap";
    public const string DrawerGap = "clearances.drawerGap";
    public const string HingeClearance = "clearances.hingeClearance";
    public const string FillerWidth = "clearances.fillerWidth";
    public const string ToeKickHeight = "clearances.toeKickHeight";
    public const string ToeKickDepth = "clearances.toeKickDepth";

    // Materials
    public const string DefaultBoardThickness = "materials.defaultBoardThickness";
    public const string EdgeBandThickness = "materials.edgeBandThickness";
    public const string GrainDirection = "materials.grainDirection"; // "width" | "height"

    // Cabinet Types (enabled + standard sizes)
    public const string EnableBaseCabinets = "cabinets.enableBase";
    public const string EnableWallCabinets = "cabinets.enableWall";
    public const string EnableTallCabinets = "cabinets.enableTall";
    public const string EnableCornerCabinets = "cabinets.enableCorner";
    public const string StandardWidths = "cabinets.standardWidths"; // JSON array of mm values
    public const string MaxCabinetWidth = "cabinets.maxWidth";
    public const string MaxCabinetHeight = "cabinets.maxHeight";
    public const string MaxCabinetDepth = "cabinets.maxDepth";

    // Hardware
    public const string HingeType = "hardware.hingeType";        // "concealed_110" | "concealed_165" | "face_frame" | "piano"
    public const string DrawerSlideType = "hardware.drawerSlide"; // "undermount" | "sidemount" | "push_to_open"
    public const string HandleStyle = "hardware.handleStyle";    // "bar" | "knob" | "recessed" | "none"
    public const string ShelfPinType = "hardware.shelfPin";      // "metal" | "plastic" | "wood"

    // Naming
    public const string ProjectPrefix = "naming.projectPrefix";
    public const string CabinetCodeFormat = "naming.cabinetCode";   // e.g. "{type}{width}{height}"
    public const string ComponentCodeFormat = "naming.componentCode";

    // Export
    public const string CsvColumns = "export.csvColumns";        // JSON array of column names
    public const string DxfLayers = "export.dxfLayers";          // JSON object layer->color
    public const string JsonSchemaVersion = "export.jsonVersion";
}

/// <summary>
/// Default values for all preferences.
/// </summary>
public static class PreferenceDefaults
{
    public static readonly Dictionary<string, object?> DefaultValues = new()
    {
        // Units
        [PreferenceKeys.PrimaryUnit] = "mm",
        [PreferenceKeys.DecimalPrecision] = 1,
        [PreferenceKeys.AngleUnit] = "deg",

        // Standards
        [PreferenceKeys.ConstructionStandard] = "eu",
        [PreferenceKeys.HoleSystem] = 32,

        // Joinery
        [PreferenceKeys.PrimaryJoinery] = "dowel_cam",
        [PreferenceKeys.SecondaryJoinery] = "none",
        [PreferenceKeys.GlueType] = "pva",

        // Clearances (mm)
        [PreferenceKeys.DoorGap] = 2,
        [PreferenceKeys.DrawerGap] = 2,
        [PreferenceKeys.HingeClearance] = 3,
        [PreferenceKeys.FillerWidth] = 50,
        [PreferenceKeys.ToeKickHeight] = 100,
        [PreferenceKeys.ToeKickDepth] = 50,

        // Materials
        [PreferenceKeys.DefaultBoardThickness] = 18,
        [PreferenceKeys.EdgeBandThickness] = 1,
        [PreferenceKeys.GrainDirection] = "height",

        // Cabinet Types
        [PreferenceKeys.EnableBaseCabinets] = true,
        [PreferenceKeys.EnableWallCabinets] = true,
        [PreferenceKeys.EnableTallCabinets] = true,
        [PreferenceKeys.EnableCornerCabinets] = true,
        [PreferenceKeys.StandardWidths] = new[] { 150, 200, 300, 400, 450, 500, 600, 800, 900, 1000, 1200 },
        [PreferenceKeys.MaxCabinetWidth] = 1200,
        [PreferenceKeys.MaxCabinetHeight] = 2400,
        [PreferenceKeys.MaxCabinetDepth] = 600,

        // Hardware
        [PreferenceKeys.HingeType] = "concealed_110",
        [PreferenceKeys.DrawerSlideType] = "undermount",
        [PreferenceKeys.HandleStyle] = "bar",
        [PreferenceKeys.ShelfPinType] = "metal",

        // Naming
        [PreferenceKeys.ProjectPrefix] = "PRJ",
        [PreferenceKeys.CabinetCodeFormat] = "{type}{width}x{height}",
        [PreferenceKeys.ComponentCodeFormat] = "{cabinet}-{componentType}{index:D2}",

        // Export
        [PreferenceKeys.CsvColumns] = new[]
        {
            "PartId", "Name", "Type", "Width", "Height", "Depth", "Quantity",
            "Material", "MaterialCode", "GrainDirection", "EdgeTop", "EdgeBottom", "EdgeLeft", "EdgeRight",
            "BoardSpec", "Notes"
        },
        [PreferenceKeys.DxfLayers] = new Dictionary<string, int>
        {
            ["OUTLINE"] = 1,
            ["DIMENSIONS"] = 2,
            ["TEXT"] = 3,
            ["HATCH"] = 4,
            ["CENTERLINE"] = 5,
            ["DOOR_SWING"] = 6,
            ["DRAWER_FRONT"] = 7
        },
        [PreferenceKeys.JsonSchemaVersion] = 1
    };
}

/// <summary>
/// Strongly-typed accessors for common preferences.
/// </summary>
public static class UserPreferencesExtensions
{
    // Units
    public static string GetPrimaryUnit(this UserPreferences prefs) => prefs.Get(PreferenceKeys.PrimaryUnit, "mm");
    public static int GetDecimalPrecision(this UserPreferences prefs) => prefs.Get(PreferenceKeys.DecimalPrecision, 1);
    public static string GetAngleUnit(this UserPreferences prefs) => prefs.Get(PreferenceKeys.AngleUnit, "deg");

    // Standards
    public static string GetConstructionStandard(this UserPreferences prefs) => prefs.Get(PreferenceKeys.ConstructionStandard, "eu");
    public static int GetHoleSystem(this UserPreferences prefs) => prefs.Get(PreferenceKeys.HoleSystem, 32);

    // Joinery
    public static string GetPrimaryJoinery(this UserPreferences prefs) => prefs.Get(PreferenceKeys.PrimaryJoinery, "dowel_cam");
    public static string GetSecondaryJoinery(this UserPreferences prefs) => prefs.Get(PreferenceKeys.SecondaryJoinery, "none");
    public static string GetGlueType(this UserPreferences prefs) => prefs.Get(PreferenceKeys.GlueType, "pva");

    // Clearances
    public static int GetDoorGap(this UserPreferences prefs) => prefs.Get(PreferenceKeys.DoorGap, 2);
    public static int GetDrawerGap(this UserPreferences prefs) => prefs.Get(PreferenceKeys.DrawerGap, 2);
    public static int GetHingeClearance(this UserPreferences prefs) => prefs.Get(PreferenceKeys.HingeClearance, 3);
    public static int GetFillerWidth(this UserPreferences prefs) => prefs.Get(PreferenceKeys.FillerWidth, 50);
    public static int GetToeKickHeight(this UserPreferences prefs) => prefs.Get(PreferenceKeys.ToeKickHeight, 100);
    public static int GetToeKickDepth(this UserPreferences prefs) => prefs.Get(PreferenceKeys.ToeKickDepth, 50);

    // Materials
    public static int GetDefaultBoardThickness(this UserPreferences prefs) => prefs.Get(PreferenceKeys.DefaultBoardThickness, 18);
    public static int GetEdgeBandThickness(this UserPreferences prefs) => prefs.Get(PreferenceKeys.EdgeBandThickness, 1);
    public static string GetGrainDirection(this UserPreferences prefs) => prefs.Get(PreferenceKeys.GrainDirection, "height");

    // Cabinet Types
    public static bool IsBaseEnabled(this UserPreferences prefs) => prefs.Get(PreferenceKeys.EnableBaseCabinets, true);
    public static bool IsWallEnabled(this UserPreferences prefs) => prefs.Get(PreferenceKeys.EnableWallCabinets, true);
    public static bool IsTallEnabled(this UserPreferences prefs) => prefs.Get(PreferenceKeys.EnableTallCabinets, true);
    public static bool IsCornerEnabled(this UserPreferences prefs) => prefs.Get(PreferenceKeys.EnableCornerCabinets, true);
    public static int[] GetStandardWidths(this UserPreferences prefs) => prefs.Get(PreferenceKeys.StandardWidths, Array.Empty<int>());
    public static int GetMaxWidth(this UserPreferences prefs) => prefs.Get(PreferenceKeys.MaxCabinetWidth, 1200);
    public static int GetMaxHeight(this UserPreferences prefs) => prefs.Get(PreferenceKeys.MaxCabinetHeight, 2400);
    public static int GetMaxDepth(this UserPreferences prefs) => prefs.Get(PreferenceKeys.MaxCabinetDepth, 600);

    // Hardware
    public static string GetHingeType(this UserPreferences prefs) => prefs.Get(PreferenceKeys.HingeType, "concealed_110");
    public static string GetDrawerSlideType(this UserPreferences prefs) => prefs.Get(PreferenceKeys.DrawerSlideType, "undermount");
    public static string GetHandleStyle(this UserPreferences prefs) => prefs.Get(PreferenceKeys.HandleStyle, "bar");
    public static string GetShelfPinType(this UserPreferences prefs) => prefs.Get(PreferenceKeys.ShelfPinType, "metal");

    // Naming
    public static string GetProjectPrefix(this UserPreferences prefs) => prefs.Get(PreferenceKeys.ProjectPrefix, "PRJ");
    public static string GetCabinetCodeFormat(this UserPreferences prefs) => prefs.Get(PreferenceKeys.CabinetCodeFormat, "{type}{width}x{height}");
    public static string GetComponentCodeFormat(this UserPreferences prefs) => prefs.Get(PreferenceKeys.ComponentCodeFormat, "{cabinet}-{componentType}{index:D2}");

    // Export
    public static string[] GetCsvColumns(this UserPreferences prefs) => prefs.Get(PreferenceKeys.CsvColumns, Array.Empty<string>());
    public static Dictionary<string, int> GetDxfLayers(this UserPreferences prefs) => prefs.Get(PreferenceKeys.DxfLayers, new Dictionary<string, int>());
    public static int GetJsonSchemaVersion(this UserPreferences prefs) => prefs.Get(PreferenceKeys.JsonSchemaVersion, 1);
}