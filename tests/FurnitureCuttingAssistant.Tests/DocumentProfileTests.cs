using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Services;

namespace FurnitureCuttingAssistant.Tests;

public sealed class DocumentProfileTests
{
    [Fact]
    public void EmptyStoreUsesEmptyNameAndCentimetres()
    {
        var profile = new DocumentProfileService(new MemoryPreferences()).Get();
        Assert.Equal(string.Empty, profile.DocumentDisplayName);
        Assert.Equal(PdfMeasurementUnit.Centimetres, profile.PdfMeasurementUnit);
    }

    [Theory]
    [InlineData(PdfMeasurementUnit.Centimetres)]
    [InlineData(PdfMeasurementUnit.Millimetres)]
    public void SaveEditAndRestartEquivalentReadPersistedValues(PdfMeasurementUnit unit)
    {
        var store = new MemoryPreferences(); var first = new DocumentProfileService(store);
        first.Save(new("DC Forma", unit));
        var restarted = new DocumentProfileService(store);
        Assert.Equal(new DocumentProfile("DC Forma", unit), restarted.Get());
        restarted.Save(new("Petar Petrović", unit));
        Assert.Equal("Petar Petrović", new DocumentProfileService(store).Get().DocumentDisplayName);
    }

    private sealed class MemoryPreferences : IPreferenceStore
    {
        private readonly Dictionary<string, string> values = [];
        public string? Get(string key, string? defaultValue) => values.TryGetValue(key, out var value) ? value : defaultValue;
        public void Set(string key, string value) => values[key] = value;
    }
}
