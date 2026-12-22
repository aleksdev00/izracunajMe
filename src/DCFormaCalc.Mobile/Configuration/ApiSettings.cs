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

    public int TimeoutSeconds { get; set; } = 90;

    public static ApiSettings Load()
    {
        Assembly assembly = typeof(ApiSettings).Assembly;

        // Try production config first (appsettings.json)
        string? resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("appsettings.json", StringComparison.OrdinalIgnoreCase) &&
                                    !name.EndsWith("appsettings.Development.json", StringComparison.OrdinalIgnoreCase));

        if (resourceName is not null)
        {
            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is not null)
            {
                using var document = JsonDocument.Parse(stream);
                if (document.RootElement.TryGetProperty("ApiSettings", out JsonElement section))
                {
                    ApiSettings? parsed = JsonSerializer.Deserialize<ApiSettings>(
                        section.GetRawText(),
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                    if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.BaseUrl) &&
                        !parsed.BaseUrl.Contains("YOUR_LAN_IP", StringComparison.OrdinalIgnoreCase) &&
                        !parsed.BaseUrl.Contains("YOUR_API_URL", StringComparison.OrdinalIgnoreCase))
                    {
                        return parsed;
                    }
                }
            }
        }

        // Fall back to Development config (for emulator/local debugging)
        resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("appsettings.Development.json", StringComparison.OrdinalIgnoreCase));

        if (resourceName is not null)
        {
            using Stream? stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is not null)
            {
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
            }
        }

        // Default fallback (emulator)
        return new ApiSettings();
    }
}
