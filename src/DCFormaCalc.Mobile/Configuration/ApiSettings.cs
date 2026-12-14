using System.Reflection;
using System.Text.Json;

namespace DCFormaCalc.Mobile.Configuration;

/// <summary>
/// HTTP API endpoint configuration for the mobile client.
/// Android emulators reach host localhost via 10.0.2.2.
/// </summary>
public sealed class ApiSettings
{
    public string BaseUrl { get; set; } = "http://10.0.2.2:5200";

    public int TimeoutSeconds { get; set; } = 10;

    public static ApiSettings Load()
    {
        Assembly assembly = typeof(ApiSettings).Assembly;
        string? resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("appsettings.Development.json", StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            return new ApiSettings();
        }

        using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            return new ApiSettings();
        }

        using var document = JsonDocument.Parse(stream);
        if (document.RootElement.TryGetProperty("ApiSettings", out JsonElement section))
        {
            ApiSettings? parsed = JsonSerializer.Deserialize<ApiSettings>(
                section.GetRawText(),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.BaseUrl))
            {
                return parsed;
            }
        }

        return new ApiSettings();
    }
}
