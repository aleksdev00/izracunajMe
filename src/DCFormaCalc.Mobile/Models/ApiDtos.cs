namespace DCFormaCalc.Mobile.Models;

public sealed record RegisterRequest(string Email, string Password, string DisplayName);
public sealed record LoginRequest(string Email, string Password);
public sealed record UserProfileDto(Guid Id, string Email, string DisplayName);
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAtUtc, UserProfileDto User);
public sealed record CreateProjectRequest(string Name, string? Description = null);
public sealed record ProjectSummaryDto(
    Guid Id,
    string Name,
    string? Description,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

// Kitchen DTOs
public sealed record CreateKitchenRequest(
    string Name,
    int WidthMm,
    int DepthMm,
    int HeightMm);

public sealed record UpdateKitchenRequest(
    string Name,
    int WidthMm,
    int DepthMm,
    int HeightMm);

public sealed record KitchenSummaryDto(
    Guid Id,
    Guid ProjectId,
    string Name,
    int WidthMm,
    int DepthMm,
    int HeightMm,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

// Cabinet DTOs
public sealed record CreateCabinetRequest(
    string Name,
    int Type, // 1=Base, 2=Wall, 3=Tall, 4=Corner
    int WidthMm,
    int HeightMm,
    int DepthMm,
    int DoorCount,
    int DrawerCount,
    int[] DrawerHeightsMm,
    int ShelfCount,
    int HingeSide, // 1=Left, 2=Right
    bool HasToeKick,
    int ToeKickHeightMm,
    int ToeKickDepthMm,
    bool HasBackPanel,
    string? MaterialCode,
    Guid? BoardSpecificationId,
    int PositionX,
    int PositionY,
    int RotationDegrees);

public sealed record CabinetSummaryDto(
    Guid Id,
    Guid KitchenId,
    string Name,
    int Type,
    int WidthMm,
    int HeightMm,
    int DepthMm,
    int PositionX,
    int PositionY,
    int RotationDegrees);

public sealed record CabinetComponentDto(
    Guid Id,
    Guid CabinetId,
    string Name,
    int Type,
    int WidthMm,
    int HeightMm,
    int DepthMm,
    int Quantity,
    string GrainDirection);

// Blueprint DTOs
public sealed record GenerateBlueprintRequest(Guid ConstructionRuleId);

public sealed record BlueprintDto(
    Guid KitchenId,
    string KitchenName,
    int RoomWidthMm,
    int RoomDepthMm,
    int RoomHeightMm,
    IReadOnlyList<WallSegmentDto> Walls,
    IReadOnlyList<WallOpeningDto> Openings,
    IReadOnlyList<CabinetLayoutDto> Cabinets,
    IReadOnlyList<DimensionLineDto> Dimensions);

public sealed record WallSegmentDto(
    Guid Id,
    int StartX,
    int StartY,
    int EndX,
    int EndY,
    int ThicknessMm);

public sealed record WallOpeningDto(
    Guid Id,
    int Type,
    int WallIndex,
    int PositionMm,
    int WidthMm,
    int HeightMm,
    int HeightFromFloorMm);

public sealed record CabinetLayoutDto(
    Guid Id,
    string Name,
    int Type,
    int X,
    int Y,
    int WidthMm,
    int DepthMm,
    int RotationDegrees);

public sealed record DimensionLineDto(
    int StartX,
    int StartY,
    int EndX,
    int EndY,
    string Label,
    int Type);

// CutList DTOs
public sealed record GenerateCutListRequest(
    Guid ConstructionRuleId,
    int Optimization = 1); // 0=None, 1=Standard, 2=Aggressive

public sealed record ExportCutListRequest(
    Guid KitchenId,
    int Format, // 1=CSV, 2=JSON, 3=DXF, 4=PDF
    GenerateCutListRequest? GenerationOptions = null);

public sealed record ExportResultDto(
    string Content,
    string FileName,
    string ContentType);

public sealed record CutListDto(
    Guid KitchenId,
    string KitchenName,
    DateTimeOffset GeneratedAtUtc,
    IReadOnlyList<CutListItemDto> Items,
    CutListSummaryDto Summary);

public sealed record CutListItemDto(
    Guid Id,
    Guid CabinetId,
    string CabinetName,
    int ComponentType,
    string ComponentName,
    int WidthMm,
    int HeightMm,
    int DepthMm,
    int Quantity,
    string GrainDirection,
    string MaterialCode,
    Guid? BoardSpecificationId,
    int BoardThicknessMm,
    int BoardWidthMm,
    int BoardHeightMm,
    IReadOnlyList<MachiningSummaryDto> Machining);

public sealed record MachiningSummaryDto(
    int DrillHoleCount,
    int EdgebandingEdgeCount,
    int DadoCutCount,
    int CutoutCount);

public sealed record CutListSummaryDto(
    int TotalParts,
    int TotalSheetsEstimated,
    double TotalAreaM2,
    double TotalLinearMetersEdgebanding,
    IReadOnlyList<MaterialSummaryDto> ByMaterial);

public sealed record MaterialSummaryDto(
    string MaterialCode,
    int PartCount,
    double AreaM2,
    int SheetsEstimated);

// Preferences DTOs - using Application layer versions
// public sealed record UpdatePreferencesRequest(Dictionary<string, object?> Values);
// public sealed record UserPreferencesDto(...);

public sealed record ApiResult<T>(bool Succeeded, T? Data, string? Error = null);
