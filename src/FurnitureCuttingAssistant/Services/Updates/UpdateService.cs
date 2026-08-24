using System.Buffers;
using System.Security.Cryptography;

namespace FurnitureCuttingAssistant.Services.Updates;

public sealed class UpdateService(IUpdateSource source, IAppVersionProvider currentApp, HttpClient httpClient, IAppUpdateInstaller installer, string cacheDirectory) : IUpdateService
{
    private const long MaximumApkBytes = 250L * 1024 * 1024;
    public const int MaximumReleaseNotesLength = 20_000;

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken = default)
    {
        var manifest = await source.GetLatestAsync(cancellationToken).ConfigureAwait(false);
        if (!Version.TryParse(Normalize(manifest.Version), out _) || manifest.VersionCode <= 0)
            throw new InvalidDataException("Update manifest contains an invalid version.");
        if (!Uri.TryCreate(manifest.ApkUrl, UriKind.Absolute, out var download) || download.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("Update manifest must contain an HTTPS APK URL.");
        if (!Version.TryParse(Normalize(currentApp.Version), out _))
            throw new InvalidDataException("Current application version is invalid.");
        if (manifest.ReleaseNotes?.Length > MaximumReleaseNotesLength)
            throw new InvalidDataException("Update release notes are too large.");
        var hash = NormalizeHash(manifest.Sha256);
        return new(currentApp.Version, manifest.Version, manifest.VersionCode, manifest.VersionCode > currentApp.VersionCode, manifest.ReleaseNotes, download, hash);
    }

    public async Task<UpdateInstallStatus> DownloadAndInstallAsync(UpdateCheckResult update, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        if (!update.IsUpdateAvailable || update.DownloadUri is null || update.DownloadUri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("No valid update is available for download.");
        var expectedHash = NormalizeHash(update.Sha256);
        if (expectedHash is null) throw new InvalidDataException("Update manifest must contain a SHA-256 hash.");
        Directory.CreateDirectory(cacheDirectory);
        var finalPath = Path.Combine(cacheDirectory, $"izracunaj-me-{update.LatestVersionCode}.apk");
        var partialPath = finalPath + ".partial";
        DeleteIfExists(partialPath);
        try
        {
            using var response = await httpClient.GetAsync(update.DownloadUri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var length = response.Content.Headers.ContentLength;
            if (length is > MaximumApkBytes) throw new InvalidDataException("APK is too large.");
            await using var input = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            await using var output = new FileStream(partialPath, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, true);
            using var sha = SHA256.Create();
            var buffer = ArrayPool<byte>.Shared.Rent(81920);
            long total = 0;
            try
            {
                int read;
                while ((read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken).ConfigureAwait(false)) > 0)
                {
                    total += read;
                    if (total > MaximumApkBytes) throw new InvalidDataException("APK is too large.");
                    await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
                    sha.TransformBlock(buffer, 0, read, null, 0);
                    if (length is > 0) progress?.Report(Math.Min(1d, (double)total / length.Value));
                }
                sha.TransformFinalBlock([], 0, 0);
            }
            finally { ArrayPool<byte>.Shared.Return(buffer); }
            await output.FlushAsync(cancellationToken).ConfigureAwait(false);
            if (total < 4) throw new InvalidDataException("Downloaded APK is empty or truncated.");
            output.Position = 0;
            if (output.ReadByte() != 'P' || output.ReadByte() != 'K') throw new InvalidDataException("Downloaded file is not an APK.");
            var actualHash = Convert.ToHexString(sha.Hash!);
            if (expectedHash is not null && !CryptographicOperations.FixedTimeEquals(Convert.FromHexString(expectedHash), Convert.FromHexString(actualHash)))
                throw new UpdateHashMismatchException();
            output.Close();
            File.Move(partialPath, finalPath, true);
            progress?.Report(1d);
            return await installer.OpenInstallerAsync(finalPath, cancellationToken).ConfigureAwait(false);
        }
        catch { DeleteIfExists(partialPath); throw; }
    }

    public static string? NormalizeHash(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var normalized = value.Trim().Replace(":", "", StringComparison.Ordinal).ToUpperInvariant();
        if (normalized.Length != 64 || normalized.Any(c => !Uri.IsHexDigit(c)))
            throw new InvalidDataException("Update manifest contains a malformed SHA-256 hash.");
        return normalized;
    }

    private static string Normalize(string value) { ArgumentException.ThrowIfNullOrWhiteSpace(value); return value.Trim().TrimStart('v', 'V').Split('-', '+')[0]; }
    private static void DeleteIfExists(string path) { if (File.Exists(path)) File.Delete(path); }
}

public sealed class UpdateHashMismatchException : Exception;
