using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Features.Shared.Presentation;

namespace FurnitureCuttingAssistant.Features.Projects;

public sealed record MaterialUsageCardModel(string Name, string ThicknessText, string DistinctPartsText, string PiecesText, string AreaText)
{
    public static MaterialUsageCardModel From(MaterialUsageSummary value) => new(value.MaterialName,
        $"{NumericPresentation.Decimal(value.MaterialThicknessMm)} mm",
        value.DistinctPartCount == 1 ? "1 različit deo" : $"{value.DistinctPartCount} različitih delova",
        value.PhysicalPieceCount == 1 ? "1 komad" : $"{value.PhysicalPieceCount} komada",
        $"Ukupna sirova pravougaona površina: {value.TotalRawAreaSquareMetres.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("sr-Latn-RS"))} m²");
}

public sealed record EdgeBandUsageCardModel(string Name, string ThicknessText, string LengthText)
{
    public static EdgeBandUsageCardModel From(EdgeBandUsageSummary value) => new(value.EdgeBandName,
        $"{NumericPresentation.Decimal(value.EdgeBandThicknessMm)} mm",
        $"{value.TotalLengthMetres.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("sr-Latn-RS"))} m");
}
