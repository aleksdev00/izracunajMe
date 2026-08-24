using Microsoft.Extensions.Logging;

namespace FurnitureCuttingAssistant.Services.Updates;

public sealed class AutomaticUpdateCoordinator(
    IUpdateService updates,
    Services.ISettingsPlatformService platform,
    Microsoft.Extensions.Logging.ILogger<AutomaticUpdateCoordinator> logger) : IAutomaticUpdateCoordinator
{
    private int started;
    public async Task CheckOnceAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref started, 1) != 0) return;
        try
        {
            logger.LogInformation("Automatic update check started.");
            var result = await updates.CheckAsync(cancellationToken);
            logger.LogInformation(
                "Automatic update manifest result: latest version {LatestVersion}, update available: {IsUpdateAvailable}.",
                result.LatestVersion, result.IsUpdateAvailable);
            if (!result.IsUpdateAvailable)
            {
                logger.LogInformation("Automatic update check found no update.");
                return;
            }

            logger.LogInformation("Automatic update is available; prompt presentation started.");
            var accepted = await platform.ShowUpdateAsync(result.LatestVersion, result.ReleaseNotes);
            logger.LogInformation("Automatic update prompt choice: {Choice}.", accepted ? "Update" : "Later");
            if (accepted)
                await platform.DownloadAndInstallUpdateAsync(result, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Automatic update check failed; the failure is intentionally silent to the user.");
        }
    }
}
