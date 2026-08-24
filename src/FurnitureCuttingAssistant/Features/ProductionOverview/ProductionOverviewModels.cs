using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using System.Globalization;

namespace FurnitureCuttingAssistant.Features.ProductionOverview;

public sealed record OverviewMaterialModel(string Name, string Metadata, string AreaText)
{
    public static OverviewMaterialModel From(MaterialUsageSummary value)
    {
        var type = value.MaterialType switch { MaterialType.Chipboard => "Iveral", MaterialType.Worktop => "Radna ploča", MaterialType.HdfHardboard => "HDF", MaterialType.Mdf => "MDF", _ => "Ostalo" };
        var metadata = string.Join(" · ", new[] { value.MaterialCode, type, $"{NumericPresentation.Decimal(value.MaterialThicknessMm)} mm" }.Where(x => !string.IsNullOrWhiteSpace(x)));
        return new(value.MaterialName, metadata, $"{value.TotalRawAreaSquareMetres.ToString("N2", CultureInfo.GetCultureInfo("sr-Latn-RS"))} m²");
    }
}
public sealed record OverviewEdgeBandModel(string Name, string ThicknessText, string LengthText)
{
    public static OverviewEdgeBandModel From(EdgeBandUsageSummary value) => new(value.EdgeBandName, $"{NumericPresentation.Decimal(value.EdgeBandThicknessMm)} mm", $"{value.TotalLengthMetres.ToString("N2", CultureInfo.GetCultureInfo("sr-Latn-RS"))} m");
}
public sealed record OverviewWarningModel(string Message, ProductionOverviewWarningTarget Target, Guid? TargetId);
