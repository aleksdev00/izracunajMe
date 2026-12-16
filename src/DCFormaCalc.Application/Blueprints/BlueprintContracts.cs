namespace DCFormaCalc.Application.Blueprints;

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
    OpeningType Type,
    int WallIndex,
    int PositionMm,
    int WidthMm,
    int HeightMm,
    int HeightFromFloorMm);

public sealed record CabinetLayoutDto(
    Guid Id,
    string Name,
    CabinetType Type,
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
    DimensionType Type);

public enum OpeningType
{
    Door = 1,
    Window = 2,
    Appliance = 3
}

public enum CabinetType
{
    Base = 1,
    Wall = 2,
    Tall = 3,
    Corner = 4
}

public enum DimensionType
{
    Overall = 1,
    Wall = 2,
    Opening = 3,
    Cabinet = 4,
    Clearance = 5
}

public sealed record GenerateBlueprintRequest(
    Guid ConstructionRuleId);