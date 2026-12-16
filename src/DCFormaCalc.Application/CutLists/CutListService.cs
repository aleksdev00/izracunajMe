using DCFormaCalc.Application.Cabinets;
using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.Common.Models;
using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.CutLists;

public sealed class CutListService(
    ICurrentUserService currentUser,
    IKitchenRepository kitchenRepository,
    ICabinetRepository cabinetRepository,
    ICabinetGenerator cabinetGenerator,
    IConstructionRuleRepository constructionRuleRepository) : ICutListService
{
    public async Task<ServiceResult<CutListDto>> GenerateAsync(Guid kitchenId, GenerateCutListRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<CutListDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<CutListDto>.Failure("not_found", "Kitchen not found.");
        }

        var cabinets = await cabinetRepository.ListByKitchenAsync(kitchenId, cancellationToken);
        var ruleSet = await constructionRuleRepository.GetDefaultForUserAsync(userId, cancellationToken);

        var cutList = BuildCutList(kitchen, cabinets, ruleSet, request.Optimization);
        return ServiceResult<CutListDto>.Success(cutList);
    }

    public async Task<ServiceResult<ExportResultDto>> ExportAsync(Guid kitchenId, ExportCutListRequest request, CancellationToken cancellationToken = default)
    {
        if (!currentUser.IsAuthenticated || currentUser.UserId is null)
        {
            return ServiceResult<ExportResultDto>.Failure("unauthorized", "User must be authenticated.");
        }

        var userId = currentUser.UserId.Value;
        var kitchen = await kitchenRepository.GetByIdForOwnerAsync(kitchenId, userId, cancellationToken);

        if (kitchen is null)
        {
            return ServiceResult<ExportResultDto>.Failure("not_found", "Kitchen not found.");
        }

        var cabinets = await cabinetRepository.ListByKitchenAsync(kitchenId, cancellationToken);
        var ruleSet = await constructionRuleRepository.GetDefaultForUserAsync(userId, cancellationToken);

        var generationOptions = request.GenerationOptions ?? new GenerateCutListRequest(Guid.Empty);
        var cutList = BuildCutList(kitchen, cabinets, ruleSet, generationOptions.Optimization);

        var export = request.Format switch
        {
            ExportFormat.Csv => ExportCsv(cutList),
            ExportFormat.Json => ExportJson(cutList),
            ExportFormat.Dxf => ExportDxf(cutList),
            ExportFormat.Pdf => ExportPdf(cutList),
            _ => throw new ArgumentOutOfRangeException(nameof(request.Format))
        };

        return ServiceResult<ExportResultDto>.Success(export);
    }

    private CutListDto BuildCutList(
        Kitchen kitchen,
        IReadOnlyList<Cabinet> cabinets,
        ConstructionRule? ruleSet,
        OptimizationLevel optimization)
    {
        var items = new List<CutListItemDto>();
        int defaultBoardThickness = ruleSet?.DefaultBoardThicknessMm ?? 18;
        int defaultBoardWidth = 2800;
        int defaultBoardHeight = 2070;

        foreach (var cabinet in cabinets)
        {
            var components = cabinetGenerator.GenerateComponents(cabinet, ruleSet!);
            
            foreach (var component in components)
            {
                var machining = SummarizeMachining(component.Machining);
                var materialCode = cabinet.Configuration.MaterialCode ?? "DEFAULT";
                var boardSpecId = cabinet.Configuration.BoardSpecificationId;

                items.Add(new CutListItemDto(
                    component.Id,
                    cabinet.Id,
                    cabinet.Name,
                    component.Type,
                    component.Name,
                    component.WidthMm,
                    component.HeightMm,
                    component.DepthMm,
                    component.Quantity,
                    component.GrainDirection,
                    materialCode,
                    boardSpecId,
                    defaultBoardThickness,
                    defaultBoardWidth,
                    defaultBoardHeight,
                    machining));
            }
        }

        // Apply optimization if requested
        if (optimization != OptimizationLevel.None)
        {
            items = OptimizeCutList(items, defaultBoardWidth, defaultBoardHeight, defaultBoardThickness, optimization);
        }

        var summary = CalculateSummary(items, defaultBoardWidth, defaultBoardHeight, defaultBoardThickness);

        return new CutListDto(
            kitchen.Id,
            kitchen.Name,
            DateTimeOffset.UtcNow,
            items,
            summary);
    }

    private static MachiningSummaryDto SummarizeMachining(MachiningInstructions machining)
    {
        return new MachiningSummaryDto(
            machining.DrillHoles.Count,
            machining.Edgebanding.Count,
            machining.DadoCuts.Count,
            machining.Cutouts.Count);
    }

    private static List<CutListItemDto> OptimizeCutList(
        List<CutListItemDto> items,
        int boardWidth,
        int boardHeight,
        int boardThickness,
        OptimizationLevel level)
    {
        // Simple optimization: sort by area descending for better nesting
        // In a real implementation, this would use a proper 2D bin packing algorithm
        var optimized = items
            .OrderByDescending(i => (double)i.WidthMm * i.HeightMm)
            .ToList();

        // For aggressive optimization, we could also rotate parts to fit better
        if (level == OptimizationLevel.Aggressive)
        {
            // Try rotating parts where it saves space
            foreach (var item in optimized)
            {
                if (item.WidthMm > item.HeightMm && item.HeightMm <= boardWidth && item.WidthMm <= boardHeight)
                {
                    // Part fits better rotated - note this in a real implementation
                }
            }
        }

        return optimized;
    }

    private static CutListSummaryDto CalculateSummary(
        List<CutListItemDto> items,
        int boardWidth,
        int boardHeight,
        int boardThickness)
    {
        int totalParts = items.Sum(i => i.Quantity);
        double totalAreaMm2 = items.Sum(i => (double)i.WidthMm * i.HeightMm * i.Quantity);
        double totalAreaM2 = totalAreaMm2 / 1_000_000.0;
        
        double boardAreaMm2 = (double)boardWidth * boardHeight;
        int totalSheetsEstimated = (int)Math.Ceiling(totalAreaMm2 / boardAreaMm2 * 1.15); // 15% waste factor

        double totalEdgebandingMm = items.Sum(i => 
            (double)i.Quantity * (2 * (i.WidthMm + i.HeightMm)) * i.Machining.EdgebandingEdgeCount);
        double totalLinearMetersEdgebanding = totalEdgebandingMm / 1000.0;

        var byMaterial = items
            .GroupBy(i => i.MaterialCode)
            .Select(g => new MaterialSummaryDto(
                g.Key,
                g.Sum(i => i.Quantity),
                g.Sum(i => (double)i.WidthMm * i.HeightMm * i.Quantity) / 1_000_000.0,
                (int)Math.Ceiling(g.Sum(i => (double)i.WidthMm * i.HeightMm * i.Quantity) / boardAreaMm2 * 1.15)))
            .ToList();

        return new CutListSummaryDto(
            totalParts,
            totalSheetsEstimated,
            totalAreaM2,
            totalLinearMetersEdgebanding,
            byMaterial);
    }

    private static ExportResultDto ExportCsv(CutListDto cutList)
    {
        var csv = new System.Text.StringBuilder();
        csv.AppendLine("Cabinet Name,Component Name,Type,Width (mm),Height (mm),Depth (mm),Quantity,Grain Direction,Material,Board Spec ID,Drill Holes,Edgebanding Edges,Dado Cuts,Cutouts");
        
        foreach (var item in cutList.Items)
        {
            csv.AppendLine($"{EscapeCsv(item.CabinetName)},{EscapeCsv(item.ComponentName)},{item.ComponentType},{item.WidthMm},{item.HeightMm},{item.DepthMm},{item.Quantity},{EscapeCsv(item.GrainDirection)},{EscapeCsv(item.MaterialCode)},{item.BoardSpecificationId},{item.Machining.DrillHoleCount},{item.Machining.EdgebandingEdgeCount},{item.Machining.DadoCutCount},{item.Machining.CutoutCount}");
        }

        // Add summary section
        csv.AppendLine();
        csv.AppendLine("SUMMARY");
        csv.AppendLine($"Total Parts,{cutList.Summary.TotalParts}");
        csv.AppendLine($"Total Sheets Estimated,{cutList.Summary.TotalSheetsEstimated}");
        csv.AppendLine($"Total Area (m2),{cutList.Summary.TotalAreaM2:F2}");
        csv.AppendLine($"Total Edgebanding (m),{cutList.Summary.TotalLinearMetersEdgebanding:F2}");
        
        csv.AppendLine();
        csv.AppendLine("By Material");
        csv.AppendLine("Material,Part Count,Area (m2),Sheets Estimated");
        foreach (var mat in cutList.Summary.ByMaterial)
        {
            csv.AppendLine($"{EscapeCsv(mat.MaterialCode)},{mat.PartCount},{mat.AreaM2:F2},{mat.SheetsEstimated}");
        }

        string fileName = $"{cutList.KitchenName}_CutList_{DateTimeOffset.UtcNow:yyyyMMdd}.csv";
        return new ExportResultDto(csv.ToString(), fileName, "text/csv");
    }

    private static ExportResultDto ExportJson(CutListDto cutList)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(cutList, new System.Text.Json.JsonSerializerOptions 
        { 
            WriteIndented = true 
        });
        
        string fileName = $"{cutList.KitchenName}_CutList_{DateTimeOffset.UtcNow:yyyyMMdd}.json";
        return new ExportResultDto(json, fileName, "application/json");
    }

    private static ExportResultDto ExportDxf(CutListDto cutList)
    {
        // Generate a basic DXF file with part outlines
        var dxf = new System.Text.StringBuilder();
        dxf.AppendLine("0");
        dxf.AppendLine("SECTION");
        dxf.AppendLine("2");
        dxf.AppendLine("HEADER");
        dxf.AppendLine("0");
        dxf.AppendLine("ENDSEC");
        dxf.AppendLine("0");
        dxf.AppendLine("SECTION");
        dxf.AppendLine("2");
        dxf.AppendLine("TABLES");
        dxf.AppendLine("0");
        dxf.AppendLine("ENDSEC");
        dxf.AppendLine("0");
        dxf.AppendLine("SECTION");
        dxf.AppendLine("2");
        dxf.AppendLine("BLOCKS");
        dxf.AppendLine("0");
        dxf.AppendLine("ENDSEC");
        dxf.AppendLine("0");
        dxf.AppendLine("SECTION");
        dxf.AppendLine("2");
        dxf.AppendLine("ENTITIES");

        double currentY = 0;
        double spacing = 50; // mm between parts

        foreach (var item in cutList.Items)
        {
            for (int q = 0; q < item.Quantity; q++)
            {
                double x = 0;
                double y = currentY;
                double w = item.WidthMm;
                double h = item.HeightMm;

                // Draw rectangle as LWPOLYLINE
                dxf.AppendLine("0");
                dxf.AppendLine("LWPOLYLINE");
                dxf.AppendLine("8");
                dxf.AppendLine("0"); // Layer
                dxf.AppendLine("90");
                dxf.AppendLine("4"); // 4 vertices
                dxf.AppendLine("70");
                dxf.AppendLine("1"); // Closed
                dxf.AppendLine("10");
                dxf.AppendLine(x.ToString("F3"));
                dxf.AppendLine("20");
                dxf.AppendLine(y.ToString("F3"));
                dxf.AppendLine("10");
                dxf.AppendLine((x + w).ToString("F3"));
                dxf.AppendLine("20");
                dxf.AppendLine(y.ToString("F3"));
                dxf.AppendLine("10");
                dxf.AppendLine((x + w).ToString("F3"));
                dxf.AppendLine("20");
                dxf.AppendLine((y + h).ToString("F3"));
                dxf.AppendLine("10");
                dxf.AppendLine(x.ToString("F3"));
                dxf.AppendLine("20");
                dxf.AppendLine((y + h).ToString("F3"));

                // Add text label
                dxf.AppendLine("0");
                dxf.AppendLine("TEXT");
                dxf.AppendLine("8");
                dxf.AppendLine("0");
                dxf.AppendLine("10");
                dxf.AppendLine((x + 10).ToString("F3"));
                dxf.AppendLine("20");
                dxf.AppendLine((y + 10).ToString("F3"));
                dxf.AppendLine("40");
                dxf.AppendLine("50"); // Text height
                dxf.AppendLine("1");
                dxf.AppendLine($"{item.ComponentName} ({item.CabinetName})");

                currentY += h + spacing;
            }
        }

        dxf.AppendLine("0");
        dxf.AppendLine("ENDSEC");
        dxf.AppendLine("0");
        dxf.AppendLine("EOF");

        string fileName = $"{cutList.KitchenName}_CutList_{DateTimeOffset.UtcNow:yyyyMMdd}.dxf";
        return new ExportResultDto(dxf.ToString(), fileName, "application/dxf");
    }

    private static ExportResultDto ExportPdf(CutListDto cutList)
    {
        // Generate HTML that can be printed to PDF
        var html = new System.Text.StringBuilder();
        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html>");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset='utf-8'>");
        html.AppendLine($"<title>{System.Net.WebUtility.HtmlEncode(cutList.KitchenName)} - Cut List</title>");
        html.AppendLine("<style>");
        html.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
        html.AppendLine("h1 { color: #333; }");
        html.AppendLine("table { border-collapse: collapse; width: 100%; margin-bottom: 20px; font-size: 12px; }");
        html.AppendLine("th, td { border: 1px solid #ddd; padding: 8px; text-align: left; }");
        html.AppendLine("th { background-color: #f2f2f2; }");
        html.AppendLine(".summary { background: #f9f9f9; padding: 15px; border-radius: 5px; margin-bottom: 20px; }");
        html.AppendLine(".summary-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 15px; }");
        html.AppendLine(".summary-item { background: white; padding: 10px; border: 1px solid #ddd; border-radius: 3px; }");
        html.AppendLine(".summary-label { font-weight: bold; color: #666; font-size: 11px; }");
        html.AppendLine(".summary-value { font-size: 18px; color: #333; }");
        html.AppendLine("@media print { body { margin: 0; } .no-print { display: none; } }");
        html.AppendLine("</style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");
        html.AppendLine($"<h1>{System.Net.WebUtility.HtmlEncode(cutList.KitchenName)} - Cut List</h1>");
        html.AppendLine($"<p>Generated: {cutList.GeneratedAtUtc:yyyy-MM-dd HH:mm} UTC</p>");
        
        html.AppendLine("<div class='summary'>");
        html.AppendLine("<div class='summary-grid'>");
        html.AppendLine($"<div class='summary-item'><div class='summary-label'>Total Parts</div><div class='summary-value'>{cutList.Summary.TotalParts}</div></div>");
        html.AppendLine($"<div class='summary-item'><div class='summary-label'>Sheets Estimated</div><div class='summary-value'>{cutList.Summary.TotalSheetsEstimated}</div></div>");
        html.AppendLine($"<div class='summary-item'><div class='summary-label'>Total Area (m²)</div><div class='summary-value'>{cutList.Summary.TotalAreaM2:F2}</div></div>");
        html.AppendLine($"<div class='summary-item'><div class='summary-label'>Edgebanding (m)</div><div class='summary-value'>{cutList.Summary.TotalLinearMetersEdgebanding:F2}</div></div>");
        html.AppendLine("</div>");
        html.AppendLine("</div>");

        html.AppendLine("<h2>Parts</h2>");
        html.AppendLine("<table>");
        html.AppendLine("<thead><tr><th>Cabinet</th><th>Component</th><th>Type</th><th>W (mm)</th><th>H (mm)</th><th>D (mm)</th><th>Qty</th><th>Grain</th><th>Material</th><th>Drill</th><th>Edge</th><th>Dado</th><th>Cutout</th></tr></thead>");
        html.AppendLine("<tbody>");
        
        foreach (var item in cutList.Items)
        {
            html.AppendLine($"<tr>");
            html.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(item.CabinetName)}</td>");
            html.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(item.ComponentName)}</td>");
            html.AppendLine($"<td>{item.ComponentType}</td>");
            html.AppendLine($"<td>{item.WidthMm}</td>");
            html.AppendLine($"<td>{item.HeightMm}</td>");
            html.AppendLine($"<td>{item.DepthMm}</td>");
            html.AppendLine($"<td>{item.Quantity}</td>");
            html.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(item.GrainDirection)}</td>");
            html.AppendLine($"<td>{System.Net.WebUtility.HtmlEncode(item.MaterialCode)}</td>");
            html.AppendLine($"<td>{item.Machining.DrillHoleCount}</td>");
            html.AppendLine($"<td>{item.Machining.EdgebandingEdgeCount}</td>");
            html.AppendLine($"<td>{item.Machining.DadoCutCount}</td>");
            html.AppendLine($"<td>{item.Machining.CutoutCount}</td>");
            html.AppendLine($"</tr>");
        }
        
        html.AppendLine("</tbody></table>");

        html.AppendLine("<h2>By Material</h2>");
        html.AppendLine("<table>");
        html.AppendLine("<thead><tr><th>Material</th><th>Parts</th><th>Area (m²)</th><th>Sheets</th></tr></thead>");
        html.AppendLine("<tbody>");
        
        foreach (var mat in cutList.Summary.ByMaterial)
        {
            html.AppendLine($"<tr><td>{System.Net.WebUtility.HtmlEncode(mat.MaterialCode)}</td><td>{mat.PartCount}</td><td>{mat.AreaM2:F2}</td><td>{mat.SheetsEstimated}</td></tr>");
        }
        
        html.AppendLine("</tbody></table>");

        html.AppendLine("<div class='no-print' style='margin-top: 30px; padding: 15px; background: #e8f5e9; border-radius: 5px;'>");
        html.AppendLine("<strong>Print Instructions:</strong> Use your browser's Print function (Ctrl+P) and select 'Save as PDF' or your PDF printer.");
        html.AppendLine("</div>");

        html.AppendLine("</body></html>");

        string fileName = $"{cutList.KitchenName}_CutList_{DateTimeOffset.UtcNow:yyyyMMdd}.html";
        return new ExportResultDto(html.ToString(), fileName, "text/html");
    }

    private static string EscapeCsv(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
        {
            return '"' + value.Replace("\"", "\"\"") + '"';
        }
        return value;
    }
}