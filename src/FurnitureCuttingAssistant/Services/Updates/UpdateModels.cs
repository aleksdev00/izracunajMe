using System.Text.Json.Serialization;

namespace FurnitureCuttingAssistant.Services.Updates;

public sealed record UpdateManifest(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("versionCode")] int VersionCode,
    [property: JsonPropertyName("apkUrl")] string ApkUrl,
    [property: JsonPropertyName("releaseNotes")] string? ReleaseNotes);

public sealed record UpdateCheckResult(string CurrentVersion, string LatestVersion, bool IsUpdateAvailable, string? ReleaseNotes, Uri? DownloadUri);

public interface IUpdateSource
{
    Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default);
}

public interface IUpdateService
{
    Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default);
}
