using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;

namespace FurnitureCuttingAssistant.Services;

public interface IPreferenceStore
{
    string? Get(string key, string? defaultValue);
    void Set(string key, string value);
}

#if ANDROID
public sealed class MauiPreferenceStore : IPreferenceStore
{
    public string? Get(string key, string? defaultValue) => Preferences.Default.Get(key, defaultValue);
    public void Set(string key, string value) => Preferences.Default.Set(key, value);
}
#endif

public sealed class DocumentProfileService(IPreferenceStore preferences) : IDocumentProfileService
{
    internal const string DisplayNameKey = "document_display_name";
    internal const string MeasurementUnitKey = "pdf_measurement_unit";

    public DocumentProfile Get()
    {
        var displayName = preferences.Get(DisplayNameKey, string.Empty)?.Trim() ?? string.Empty;
        var storedUnit = preferences.Get(MeasurementUnitKey, nameof(PdfMeasurementUnit.Centimetres));
        var unit = Enum.TryParse<PdfMeasurementUnit>(storedUnit, out var parsed) ? parsed : PdfMeasurementUnit.Centimetres;
        return new(displayName, unit);
    }

    public void Save(DocumentProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        preferences.Set(DisplayNameKey, profile.DocumentDisplayName.Trim());
        preferences.Set(MeasurementUnitKey, profile.PdfMeasurementUnit.ToString());
    }
}
