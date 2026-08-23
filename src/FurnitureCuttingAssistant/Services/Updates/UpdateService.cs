namespace FurnitureCuttingAssistant.Services.Updates;

public sealed class UpdateService(IUpdateSource source, IAppVersionProvider currentApp) : IUpdateService
{
    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        var manifest = await source.GetLatestAsync(cancellationToken).ConfigureAwait(false);
        if (!Version.TryParse(Normalize(manifest.Version), out var latest) || manifest.VersionCode <= 0)
            throw new InvalidDataException("Update manifest contains an invalid version.");
        if (!Uri.TryCreate(manifest.ApkUrl, UriKind.Absolute, out var download) || download.Scheme is not ("http" or "https"))
            throw new InvalidDataException("Update manifest contains no valid APK URL.");
        var currentVersion = currentApp.Version;
        if (!Version.TryParse(Normalize(currentVersion), out var current))
            throw new InvalidDataException("Current application version is invalid.");
        var available = manifest.VersionCode > currentApp.VersionCode && latest > current;
        return new(currentVersion, manifest.Version, available, manifest.ReleaseNotes, download);
    }

    private static string Normalize(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        return value.Trim().TrimStart('v', 'V').Split('-', '+')[0];
    }
}
