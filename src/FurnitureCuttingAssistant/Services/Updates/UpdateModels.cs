using System.Text.Json.Serialization;

namespace FurnitureCuttingAssistant.Services.Updates;

public sealed record UpdateManifest(
    [property: JsonPropertyName("version")] string Version,
    [property: JsonPropertyName("versionCode")] int VersionCode,
    [property: JsonPropertyName("apkUrl")] string ApkUrl,
    [property: JsonPropertyName("releaseNotes")] string? ReleaseNotes,
    [property: JsonPropertyName("minimumVersionCode")] int? MinimumVersionCode = null,
    [property: JsonPropertyName("publishedAt")] DateTimeOffset? PublishedAt = null,
    [property: JsonPropertyName("sha256")] string? Sha256 = null);

public sealed record UpdateCheckResult(string CurrentVersion, string LatestVersion, int LatestVersionCode, bool IsUpdateAvailable, string? ReleaseNotes, Uri? DownloadUri, string? Sha256)
{
    public UpdateCheckResult(string currentVersion, string latestVersion, bool isUpdateAvailable, string? releaseNotes, Uri? downloadUri)
        : this(currentVersion, latestVersion, 0, isUpdateAvailable, releaseNotes, downloadUri, null) { }
}
public enum UpdateInstallStatus { InstallerOpened, UnknownSourcesPermissionRequired }

public interface IUpdateSource { Task<UpdateManifest> GetLatestAsync(CancellationToken cancellationToken = default); }
public interface IAppUpdateInstaller
{
    Task<UpdateInstallStatus> OpenInstallerAsync(string apkPath, CancellationToken cancellationToken = default);
    Task OpenUnknownSourcesSettingsAsync(CancellationToken cancellationToken = default);
}
public interface IUpdateService
{
    Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default);
    Task<UpdateInstallStatus> DownloadAndInstallAsync(UpdateCheckResult update, IProgress<double>? progress = null, CancellationToken cancellationToken = default);
}
public interface IAutomaticUpdateCoordinator { Task CheckOnceAsync(CancellationToken cancellationToken = default); }
