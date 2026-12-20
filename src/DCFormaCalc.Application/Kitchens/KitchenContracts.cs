using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Kitchens;

public sealed record CreateKitchenRequest(
    string Name,
    int WidthMm,
    int DepthMm,
    int HeightMm);

public sealed record UpdateKitchenRequest(
    string? Name = null,
    int? WidthMm = null,
    int? DepthMm = null,
    int? HeightMm = null);

public sealed record KitchenSummaryDto(
    Guid Id,
    Guid ProjectId,
    string Name,
    int WidthMm,
    int DepthMm,
    int HeightMm,
    int PlinthHeightMm,
    int WorktopThicknessMm,
    int WorktopOverhangMm,
    int WallCount,
    int OpeningCount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record KitchenDetailDto(
    Guid Id,
    Guid ProjectId,
    string Name,
    int WidthMm,
    int DepthMm,
    int HeightMm,
    int PlinthHeightMm,
    int WorktopThicknessMm,
    int WorktopOverhangMm,
    IReadOnlyList<WallSegmentDto> Walls,
    IReadOnlyList<WallOpeningDto> Openings,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc);

public sealed record WallSegmentDto(
    Guid Id,
    Point2DDto Start,
    Point2DDto End,
    int ThicknessMm,
    int LengthMm);

public sealed record WallOpeningDto(
    Guid Id,
    OpeningType Type,
    int WallIndex,
    int PositionMm,
    int WidthMm,
    int HeightMm,
    int HeightFromFloorMm);

public sealed record Point2DDto(int X, int Y);

public sealed record AddOpeningRequest(
    OpeningType Type,
    int WallIndex,
    int PositionMm,
    int WidthMm,
    int HeightMm,
    int HeightFromFloorMm);

public sealed record UpdateWallsRequest(IReadOnlyList<WallSegmentDto> Walls);