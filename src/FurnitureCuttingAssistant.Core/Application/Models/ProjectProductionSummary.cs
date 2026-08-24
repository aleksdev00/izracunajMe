namespace FurnitureCuttingAssistant.Core.Application.Models;

public sealed record ProjectProductionSummary(
    Guid ProjectId,
    IReadOnlyList<MaterialUsageSummary> Materials,
    IReadOnlyList<EdgeBandUsageSummary> EdgeBands);

public sealed record MaterialUsageSummary(
    Guid MaterialId,
    string MaterialName,
    decimal MaterialThicknessMm,
    int DistinctPartCount,
    int PhysicalPieceCount,
    decimal TotalRawAreaSquareMetres,
    string? MaterialCode = null,
    FurnitureCuttingAssistant.Core.Domain.Enums.MaterialType? MaterialType = null);

public sealed record EdgeBandUsageSummary(
    Guid EdgeBandId,
    string EdgeBandName,
    decimal EdgeBandThicknessMm,
    decimal TotalLengthMetres);
