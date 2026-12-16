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

public sealed record ApiResult<T>(bool Succeeded, T? Data, string? Error = null);
