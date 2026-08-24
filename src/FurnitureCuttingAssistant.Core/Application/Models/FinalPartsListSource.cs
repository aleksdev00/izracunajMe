using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Models;

public sealed record FinalPartsListSource(
    Guid ProjectId,
    string ProjectName,
    int ElementCount,
    IReadOnlyList<FinalPartSource> Parts,
    string? ProjectNote = null,
    bool IsArchived = false,
    IReadOnlyList<FurnitureElement>? Elements = null);

public sealed record FinalPartSource(
    FurnitureElement Element,
    Part Part,
    Material? Material,
    IReadOnlyList<FinalEdgeBandSource> EdgeBands);

public sealed record FinalEdgeBandSource(EdgeBandAssignment Assignment, EdgeBand? EdgeBand);
