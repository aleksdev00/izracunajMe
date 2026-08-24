using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Application.Calculations;

public enum PartDimensionCalculationMode
{
    Direct,
    // Reserved extension point. The workshop formula is not confirmed or implemented.
    FinishedToCut
}

public enum PartDimensionAxis
{
    Length,
    Width
}

public sealed record EnteredDimension(decimal Length, decimal Width);

// These terms are explicit for future rules, but are deliberately not assigned to Part.Length/Width yet.
public sealed record FinishedDimension(decimal Length, decimal Width);
public sealed record CutDimension(decimal Length, decimal Width);

public sealed record EdgeDimensionInput(Guid? EdgeBandId, decimal? ThicknessMm);

public sealed record PartDimensionCalculationRequest(
    EnteredDimension EnteredDimension,
    PartDimensionCalculationMode Mode = PartDimensionCalculationMode.Direct,
    int? Quantity = null,
    Guid? MaterialId = null,
    decimal? MaterialThicknessMm = null,
    IReadOnlyDictionary<EdgeSide, EdgeDimensionInput>? Edges = null);

public sealed record DimensionAdjustment(
    PartDimensionAxis Axis,
    string Reason,
    string? Source,
    decimal AmountMm);

public sealed record PartDimensionCalculationResult(
    EnteredDimension EnteredDimension,
    decimal CalculatedLength,
    decimal CalculatedWidth,
    PartDimensionCalculationMode Mode,
    bool AdjustmentApplied,
    IReadOnlyList<DimensionAdjustment> Adjustments);
