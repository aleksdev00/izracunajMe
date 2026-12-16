using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.CutLists;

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
    Domain.Entities.ComponentType ComponentType,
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
    MachiningSummaryDto Machining);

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

public sealed record GenerateCutListRequest(
    Guid ConstructionRuleId,
    OptimizationLevel Optimization = OptimizationLevel.Standard);

public enum OptimizationLevel
{
    None = 0,
    Standard = 1,
    Aggressive = 2
}

public sealed record ExportCutListRequest(
    Guid KitchenId,
    ExportFormat Format,
    GenerateCutListRequest? GenerationOptions = null);

public enum ExportFormat
{
    Csv = 1,
    Json = 2,
    Dxf = 3,
    Pdf = 4
}

public sealed record ExportResultDto(
    string Content,
    string FileName,
    string ContentType);