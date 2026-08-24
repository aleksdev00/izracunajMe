using System.Globalization;
using System.Text;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace FurnitureCuttingAssistant.Services;

public sealed class PdfExportService(Func<CancellationToken, Task<byte[]>> fontLoader, TimeProvider? timeProvider = null) : IPdfExportService
{
    private const string FontFamily = "IzracunajMeOpenSans";
    private static readonly SemaphoreSlim FontLock = new(1, 1);
    private static bool fontConfigured;
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;

    public async Task<string> ExportAsync(FinalPartsList list, ProjectProductionSummary summary, DocumentProfile profile, string outputDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list); ArgumentNullException.ThrowIfNull(summary); ArgumentNullException.ThrowIfNull(profile);
        if (list.DistinctPartCount == 0 || list.MaterialGroups.All(group => group.Parts.Count == 0)) throw new InvalidOperationException("Nema delova za izvoz.");
        if (string.IsNullOrWhiteSpace(profile.DocumentDisplayName)) throw new InvalidOperationException("Naziv za dokument nije podešen.");
        if (summary.ProjectId != list.ProjectId) throw new ArgumentException("Production summary does not belong to the exported project.", nameof(summary));
        if (string.IsNullOrWhiteSpace(outputDirectory)) throw new ArgumentException("Output directory is required.", nameof(outputDirectory));
        cancellationToken.ThrowIfCancellationRequested();
        await EnsureFontAsync(cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(outputDirectory);
        var now = clock.GetLocalNow();
        var path = Path.Combine(outputDirectory, CreateSafeFileName(list.ProjectName, now));
        Render(list, summary, profile, path, now);
        return path;
    }

    public static string FormatDimension(decimal millimetres, PdfMeasurementUnit unit) =>
        (unit == PdfMeasurementUnit.Centimetres ? millimetres / 10m : millimetres)
        .ToString("0.############################", CultureInfo.GetCultureInfo("sr-Latn-RS"));

    public static string CreateSafeFileName(string projectName, DateTimeOffset generatedAt)
    {
        var normalized = RemoveDiacritics(projectName);
        var invalid = Path.GetInvalidFileNameChars().Concat("<>:\"/\\|?*").ToHashSet();
        var safe = new string(normalized.Select(ch => invalid.Contains(ch) || char.IsControl(ch) ? '_' : ch).ToArray());
        safe = string.Join('_', safe.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).Trim('.', '_');
        if (safe.Length == 0) safe = "Projekat";
        if (safe.Length > 80) safe = safe[..80].TrimEnd('.', '_');
        return $"IzracunajMe_{safe}_{generatedAt:yyyy-MM-dd}.pdf";
    }

    private async Task EnsureFontAsync(CancellationToken cancellationToken)
    {
        if (fontConfigured) return;
        await FontLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try { if (!fontConfigured) { GlobalFontSettings.FontResolver = new EmbeddedFontResolver(await fontLoader(cancellationToken).ConfigureAwait(false)); fontConfigured = true; } }
        finally { FontLock.Release(); }
    }

    private static void Render(FinalPartsList list, ProjectProductionSummary summary, DocumentProfile profile, string path, DateTimeOffset now)
    {
        using var document = new PdfDocument();
        document.Info.Title = $"Krojna lista — {list.ProjectName}"; document.Info.Author = profile.DocumentDisplayName;
        var writer = new DocumentWriter(document, profile.DocumentDisplayName, list.ProjectName);
        writer.DocumentHeader(now);
        foreach (var group in list.MaterialGroups)
        {
            writer.MaterialHeading(group.MaterialName, MaterialMetadata(group));
            foreach (var part in group.Parts) writer.Part(part, profile.PdfMeasurementUnit);
        }
        writer.SectionHeading("PREGLED MATERIJALA");
        foreach (var material in summary.Materials)
            writer.SummaryLine($"{material.MaterialName} {Number(material.MaterialThicknessMm)} mm", $"{material.PhysicalPieceCount} kom  ·  {Number(material.TotalRawAreaSquareMetres)} m²");
        writer.SmallLine("Obračunska pravougaona površina; bez optimizacije, otpada i broja tabli.", XColors.DimGray);
        if (summary.EdgeBands.Count > 0)
        {
            writer.SectionHeading("PREGLED KANTOVA");
            foreach (var band in summary.EdgeBands) writer.SummaryLine($"{band.EdgeBandName} {Number(band.EdgeBandThicknessMm)} mm", $"{Number(band.TotalLengthMetres)} m");
        }
        if (!string.IsNullOrWhiteSpace(list.ProjectNote)) { writer.SectionHeading("NAPOMENE"); writer.WrappedLine(list.ProjectNote.Trim(), 10, false, XColors.Black); }
        writer.FinishFooters(); document.Save(path);
    }

    private static string MaterialMetadata(FinalMaterialGroup group)
    {
        var values = new List<string>();
        if (!string.IsNullOrWhiteSpace(group.MaterialCode)) values.Add($"Dekor: {group.MaterialCode}");
        if (group.MaterialType.HasValue) values.Add(MaterialTypeName(group.MaterialType.Value));
        if (group.MaterialThickness.HasValue) values.Add($"{Number(group.MaterialThickness.Value)} mm");
        return string.Join("  ·  ", values);
    }
    private static string BandName(FinalEdgeBandInfo edge)
    {
        var identity = string.IsNullOrWhiteSpace(edge.EdgeBandCode) || edge.EdgeBandName.Contains(edge.EdgeBandCode, StringComparison.OrdinalIgnoreCase) ? edge.EdgeBandName : $"{edge.EdgeBandCode} · {edge.EdgeBandName}";
        return edge.EdgeBandThickness.HasValue ? $"{identity} {Number(edge.EdgeBandThickness.Value)} mm" : identity;
    }
    private static string SideName(EdgeSide side) => side switch { EdgeSide.Top => "Gore", EdgeSide.Right => "Desno", EdgeSide.Bottom => "Dole", EdgeSide.Left => "Levo", _ => side.ToString() };
    private static string MaterialTypeName(MaterialType type) => type switch { MaterialType.Chipboard => "Iverica", MaterialType.Worktop => "Radna ploča", MaterialType.HdfHardboard => "HDF / Lesonit", MaterialType.Mdf => "MDF", _ => "Ostalo" };
    private static string Number(decimal value) => value.ToString("0.##", CultureInfo.GetCultureInfo("sr-Latn-RS"));
    private static string RemoveDiacritics(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        return new string(decomposed.Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC).Replace('đ', 'd').Replace('Đ', 'D');
    }
    private sealed class EmbeddedFontResolver(byte[] font) : IFontResolver
    {
        public byte[] GetFont(string faceName) => font;
        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new(FontFamily);
    }

    private sealed class DocumentWriter
    {
        private const double Margin = 42, FooterReserved = 38;
        private readonly PdfDocument document; private readonly string displayName; private readonly string projectName;
        private PdfPage page = null!; private XGraphics graphics = null!; private double y;
        public DocumentWriter(PdfDocument document, string displayName, string projectName) { this.document = document; this.displayName = displayName; this.projectName = projectName; NewPage(false); }
        private double ContentWidth => page.Width.Point - Margin * 2;

        public void DocumentHeader(DateTimeOffset now)
        {
            WrappedLine(displayName.ToUpper(CultureInfo.GetCultureInfo("sr-Latn-RS")), 17, true, XColors.Black);
            WrappedLine("KROJNA LISTA", 12, true, XColors.Black); y += 5; Rule(1.2); y += 7;
            WrappedLine($"Projekat: {projectName}", 10, true, XColors.Black); SmallLine($"Datum: {now:dd.MM.yyyy}", XColors.Black); y += 7; Rule(.8); y += 13;
        }
        public void MaterialHeading(string name, string metadata)
        {
            EnsureSpace(58); y += 5; Rule(1.5); y += 7;
            WrappedLine(name.ToUpper(CultureInfo.GetCultureInfo("sr-Latn-RS")), 13, true, XColors.Black);
            if (!string.IsNullOrWhiteSpace(metadata)) SmallLine(metadata, XColors.DimGray); y += 7;
        }
        public void Part(FinalPartItem part, PdfMeasurementUnit unit)
        {
            EnsureSpace(48 + Math.Max(1, part.EdgeBands.Count) * 13);
            var suffix = unit == PdfMeasurementUnit.Centimetres ? "cm" : "mm";
            var dimensions = $"{FormatDimension(part.Length, unit)} × {FormatDimension(part.Width, unit)} {suffix}";
            graphics.DrawString(dimensions, Font(15, true), XBrushes.Black, new XRect(Margin, y, ContentWidth - 80, 22), XStringFormats.TopLeft);
            graphics.DrawString($"{part.Quantity} kom", Font(11, true), XBrushes.Black, new XRect(Margin + ContentWidth - 78, y + 2, 78, 19), XStringFormats.TopRight); y += 22;
            WrappedLine(part.PartName.ToUpper(CultureInfo.GetCultureInfo("sr-Latn-RS")), 10.5, true, XColors.Black);
            WrappedLine($"Element: {part.ElementName}", 8.5, false, XColors.DimGray);
            if (part.EdgeBands.Count == 0) SmallLine("Bez kanta", XColors.DimGray);
            else foreach (var edge in part.EdgeBands) WrappedLine($"Kant: {SideName(edge.Side)} — {BandName(edge)}", 9, false, XColors.Black);
            y += 8; Rule(.35, XColor.FromArgb(190, 190, 190)); y += 8;
        }
        public void SectionHeading(string value) { EnsureSpace(48); y += 12; Rule(1.2); y += 8; WrappedLine(value, 12, true, XColors.Black); y += 5; }
        public void SummaryLine(string left, string right)
        {
            EnsureSpace(31); var leftWidth = ContentWidth * .65; var lines = Wrap(left, Font(9.5, true), leftWidth); var startY = y;
            foreach (var line in lines) { graphics.DrawString(line, Font(9.5, true), XBrushes.Black, new XRect(Margin, y, leftWidth, 14), XStringFormats.TopLeft); y += 14; }
            graphics.DrawString(right, Font(9.5, false), XBrushes.Black, new XRect(Margin + leftWidth, startY, ContentWidth - leftWidth, Math.Max(14, y - startY)), XStringFormats.TopRight); y += 5;
        }
        public void SmallLine(string value, XColor color) => WrappedLine(value, 8.5, false, color);
        public void WrappedLine(string value, double size, bool bold, XColor color)
        {
            var font = Font(size, bold);
            foreach (var line in Wrap(value, font, ContentWidth)) { EnsureSpace(size + 5); graphics.DrawString(line, font, new XSolidBrush(color), new XRect(Margin, y, ContentWidth, size + 5), XStringFormats.TopLeft); y += size + 5; }
        }
        public void FinishFooters()
        {
            graphics.Dispose();
            for (var index = 0; index < document.PageCount; index++)
            {
                using var footer = XGraphics.FromPdfPage(document.Pages[index], XGraphicsPdfPageOptions.Append); var footerY = document.Pages[index].Height.Point - 27;
                footer.DrawLine(new XPen(XColor.FromArgb(170, 170, 170), .5), Margin, footerY - 7, document.Pages[index].Width.Point - Margin, footerY - 7);
                footer.DrawString(displayName, Font(8, false), XBrushes.DimGray, new XRect(Margin, footerY, ContentWidth, 12), XStringFormats.TopLeft);
                footer.DrawString($"Strana {index + 1} / {document.PageCount}", Font(8, false), XBrushes.DimGray, new XRect(Margin, footerY, ContentWidth, 12), XStringFormats.TopRight);
            }
        }
        private void EnsureSpace(double points) { if (y + points > page.Height.Point - Margin - FooterReserved) NewPage(true); }
        private void Rule(double width, XColor? color = null) => graphics.DrawLine(new XPen(color ?? XColors.Black, width), Margin, y, page.Width.Point - Margin, y);
        private IReadOnlyList<string> Wrap(string value, XFont font, double width)
        {
            var result = new List<string>();
            foreach (var paragraph in value.Replace("\r", string.Empty).Split('\n'))
            {
                var current = string.Empty;
                foreach (var word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                {
                    if (graphics.MeasureString(word, font).Width > width)
                    {
                        if (current.Length > 0) { result.Add(current); current = string.Empty; }
                        var chunk = string.Empty;
                        foreach (var character in word)
                        {
                            var candidateChunk = chunk + character;
                            if (graphics.MeasureString(candidateChunk, font).Width <= width || chunk.Length == 0) chunk = candidateChunk;
                            else { result.Add(chunk); chunk = character.ToString(); }
                        }
                        current = chunk;
                        continue;
                    }
                    var candidate = current.Length == 0 ? word : $"{current} {word}";
                    if (graphics.MeasureString(candidate, font).Width <= width || current.Length == 0) current = candidate;
                    else { result.Add(current); current = word; }
                }
                if (current.Length > 0) result.Add(current); else if (paragraph.Length == 0) result.Add(string.Empty);
            }
            return result;
        }
        private static XFont Font(double size, bool bold) => new(FontFamily, size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular, new XPdfFontOptions(PdfFontEncoding.Unicode));
        private void NewPage(bool continuation)
        {
            graphics?.Dispose(); page = document.AddPage(); page.Size = PdfSharp.PageSize.A4; graphics = XGraphics.FromPdfPage(page); y = Margin;
            if (continuation) { graphics.DrawString("KROJNA LISTA", Font(8, true), XBrushes.DimGray, new XRect(Margin, y, ContentWidth, 12), XStringFormats.TopLeft); graphics.DrawString(projectName, Font(8, false), XBrushes.DimGray, new XRect(Margin, y, ContentWidth, 12), XStringFormats.TopRight); y += 20; }
        }
    }
}
