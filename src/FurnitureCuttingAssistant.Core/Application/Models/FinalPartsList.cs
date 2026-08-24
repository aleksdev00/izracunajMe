using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Application.Models;

public sealed record FinalPartsList(
    Guid ProjectId,
    string ProjectName,
    int ElementCount,
    int DistinctPartCount,
    int TotalPieceCount,
    IReadOnlyList<FinalMaterialGroup> MaterialGroups,
    string? ProjectNote = null);

public sealed record FinalMaterialGroup(
    Guid MaterialId,
    string MaterialName,
    string? MaterialCode,
    MaterialType? MaterialType,
    decimal? MaterialThickness,
    IReadOnlyList<FinalPartItem> Parts);

public sealed record FinalPartItem(
    Guid PartId,
    Guid ElementId,
    string ElementName,
    string PartName,
    int Quantity,
    decimal Length,
    decimal Width,
    IReadOnlyList<FinalEdgeBandInfo> EdgeBands);

public sealed record FinalEdgeBandInfo(
    EdgeSide Side,
    Guid EdgeBandId,
    string EdgeBandName,
    string? EdgeBandCode,
    EdgeBandType? EdgeBandType,
    decimal? EdgeBandThickness);
