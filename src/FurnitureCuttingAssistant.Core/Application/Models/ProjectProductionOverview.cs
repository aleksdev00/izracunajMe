namespace FurnitureCuttingAssistant.Core.Application.Models;

public sealed record ProjectProductionOverview(
    Guid ProjectId,
    string ProjectName,
    string? ProjectNote,
    bool IsArchived,
    int ElementCount,
    int DistinctPartCount,
    int TotalPieceCount,
    IReadOnlyList<MaterialUsageSummary> Materials,
    IReadOnlyList<EdgeBandUsageSummary> EdgeBands,
    IReadOnlyList<ProductionOverviewWarning> Warnings);

public sealed record ProductionOverviewWarning(
    string Message,
    ProductionOverviewWarningTarget Target,
    Guid? TargetId = null);

public enum ProductionOverviewWarningTarget
{
    None,
    Project,
    Element,
    Part
}
