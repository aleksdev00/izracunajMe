using System.Globalization;
using System.Text;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;

namespace FurnitureCuttingAssistant.Services;

public sealed class PdfExportService(
    Func<CancellationToken, Task<byte[]>> fontLoader,
    TimeProvider? timeProvider = null) : IPdfExportService
{
    private const string FontFamily = "IzracunajMeOpenSans";
    private static readonly SemaphoreSlim FontLock = new(1, 1);
    private static bool fontConfigured;
    private readonly TimeProvider clock = timeProvider ?? TimeProvider.System;

    public async Task<string> ExportAsync(FinalPartsList list, string outputDirectory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(list);
        if (list.DistinctPartCount == 0 || list.MaterialGroups.All(group => group.Parts.Count == 0))
            throw new InvalidOperationException("Nema delova za izvoz.");
        if (string.IsNullOrWhiteSpace(outputDirectory)) throw new ArgumentException("Output directory is required.", nameof(outputDirectory));

        cancellationToken.ThrowIfCancellationRequested();
        await EnsureFontAsync(cancellationToken).ConfigureAwait(false);
        Directory.CreateDirectory(outputDirectory);
        var now = clock.GetLocalNow();
        var path = Path.Combine(outputDirectory, CreateSafeFileName(list.ProjectName, now));
        Render(list, path, now);
        return path;
    }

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
        try
        {
            if (fontConfigured) return;
            GlobalFontSettings.FontResolver = new EmbeddedFontResolver(await fontLoader(cancellationToken).ConfigureAwait(false));
            fontConfigured = true;
        }
        finally { FontLock.Release(); }
    }

    private static void Render(FinalPartsList list, string path, DateTimeOffset now)
    {
        using var document = new PdfDocument();
        document.Info.Title = $"Izračunaj me — {list.ProjectName}";
        var writer = new DocumentWriter(document);
        writer.Heading("Izračunaj me", 22);
        writer.Heading(list.ProjectName, 16);
        writer.Line($"Generisano: {now:dd.MM.yyyy. HH:mm}", 9, XColors.DimGray);
        writer.Space(10);
        writer.Line($"Elemenata: {list.ElementCount}    Različitih delova: {list.DistinctPartCount}    Ukupno komada: {list.TotalPieceCount}", 10, XColors.Black, true);
        writer.Space(14);

        foreach (var group in list.MaterialGroups)
        {
            writer.MaterialHeading(group.MaterialName);
            writer.Line(MaterialMetadata(group), 9, XColors.DimGray);
            writer.Space(7);
            foreach (var part in group.Parts)
            {
                writer.EnsureSpace(75);
                writer.Line(part.ElementName, 9, XColors.DimGray, true);
                writer.Line(part.PartName, 12, XColors.Black, true);
                writer.Line($"{Number(part.Length)} × {Number(part.Width)} mm    {part.Quantity} kom", 11);
                if (part.EdgeBands.Count == 0)
                {
                    writer.Line("Bez kanta", 9, XColors.DimGray);
                }
                else
                {
                    writer.Line("Kantovanje:", 9, XColors.Black, true);
                    foreach (var edge in part.EdgeBands)
                        writer.Line($"{SideName(edge.Side)} — {BandName(edge)}", 9);
                }
                writer.Space(10);
            }
            writer.Space(6);
        }
        document.Save(path);
    }

    private static string MaterialMetadata(FinalMaterialGroup group)
    {
        var values = new List<string>();
        if (!string.IsNullOrWhiteSpace(group.MaterialCode)) values.Add(group.MaterialCode);
        if (group.MaterialType.HasValue) values.Add(MaterialTypeName(group.MaterialType.Value));
        if (group.MaterialThickness.HasValue) values.Add($"{Number(group.MaterialThickness.Value)} mm");
        return values.Count == 0 ? "Podaci o materijalu nisu dostupni" : string.Join(" · ", values);
    }

    private static string BandName(FinalEdgeBandInfo edge)
    {
        var identity = string.IsNullOrWhiteSpace(edge.EdgeBandCode) || edge.EdgeBandName.Contains(edge.EdgeBandCode, StringComparison.OrdinalIgnoreCase)
            ? edge.EdgeBandName : $"{edge.EdgeBandCode} · {edge.EdgeBandName}";
        return edge.EdgeBandThickness.HasValue ? $"{identity} {Number(edge.EdgeBandThickness.Value)} mm" : identity;
    }

    private static string SideName(EdgeSide side) => side switch { EdgeSide.Top => "Gore", EdgeSide.Right => "Desno", EdgeSide.Bottom => "Dole", EdgeSide.Left => "Levo", _ => side.ToString() };
    private static string MaterialTypeName(MaterialType type) => type switch { MaterialType.Chipboard => "Iverica", MaterialType.Worktop => "Radna ploča", MaterialType.HdfHardboard => "HDF / Lesonit", MaterialType.Mdf => "MDF", _ => "Ostalo" };
    private static string Number(decimal value) => value.ToString("0.##", CultureInfo.GetCultureInfo("sr-Latn-RS"));
    private static string RemoveDiacritics(string value)
    {
        var text = value.Normalize(NormalizationForm.FormD);
        return new string(text.Where(ch => CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark).ToArray()).Normalize(NormalizationForm.FormC)
            .Replace('đ', 'd').Replace('Đ', 'D');
    }

    private sealed class EmbeddedFontResolver(byte[] font) : IFontResolver
    {
        public byte[] GetFont(string faceName) => font;
        public FontResolverInfo ResolveTypeface(string familyName, bool isBold, bool isItalic) => new(FontFamily);
    }

    private sealed class DocumentWriter
    {
        private const double Margin = 42;
        private readonly PdfDocument document;
        private PdfPage page = null!;
        private XGraphics graphics = null!;
        private double y;

        public DocumentWriter(PdfDocument document) { this.document = document; NewPage(); }
        public void Space(double points) => y += points;
        public void EnsureSpace(double points) { if (y + points > page.Height.Point - Margin) NewPage(); }
        public void Heading(string value, double size) => Line(value, size, XColors.Black, true, size + 7);
        public void MaterialHeading(string value)
        {
            EnsureSpace(55); y += 5;
            graphics.DrawRectangle(new XSolidBrush(XColor.FromArgb(235, 238, 242)), Margin, y, page.Width.Point - Margin * 2, 27);
            graphics.DrawString(value, Font(13, true), XBrushes.Black, new XRect(Margin + 8, y + 2, page.Width.Point - Margin * 2 - 16, 23), XStringFormats.CenterLeft);
            y += 33;
        }
        public void Line(string value, double size, XColor? color = null, bool bold = false, double? height = null)
        {
            var lineHeight = height ?? size + 5; EnsureSpace(lineHeight);
            graphics.DrawString(value, Font(size, bold), new XSolidBrush(color ?? XColors.Black), new XRect(Margin, y, page.Width.Point - Margin * 2, lineHeight), XStringFormats.TopLeft);
            y += lineHeight;
        }
        private static XFont Font(double size, bool bold) => new(FontFamily, size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular, new XPdfFontOptions(PdfFontEncoding.Unicode));
        private void NewPage()
        {
            graphics?.Dispose(); page = document.AddPage(); page.Size = PdfSharp.PageSize.A4;
            graphics = XGraphics.FromPdfPage(page); y = Margin;
        }
    }
}
