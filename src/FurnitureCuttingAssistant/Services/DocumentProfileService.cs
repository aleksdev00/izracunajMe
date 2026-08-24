using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Validation;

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
        var displayName = profile.DocumentDisplayName.Trim();
        if (displayName.Length > ProductionInputLimits.DocumentDisplayNameLength)
            throw new ArgumentException("Document display name is too long.", nameof(profile));
        preferences.Set(DisplayNameKey, displayName);
        preferences.Set(MeasurementUnitKey, profile.PdfMeasurementUnit.ToString());
    }
}
