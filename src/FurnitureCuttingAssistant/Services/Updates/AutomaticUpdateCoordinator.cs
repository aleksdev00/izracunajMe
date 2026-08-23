namespace FurnitureCuttingAssistant.Services.Updates;

public sealed class AutomaticUpdateCoordinator(IUpdateService updates, Services.ISettingsPlatformService platform) : IAutomaticUpdateCoordinator
{
    private int started;
    public async Task CheckOnceAsync(CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref started, 1) != 0) return;
        try
        {
            var result = await updates.CheckAsync(cancellationToken);
            if (result.IsUpdateAvailable && await platform.ShowUpdateAsync(result.LatestVersion, result.ReleaseNotes))
                await platform.DownloadAndInstallUpdateAsync(result, cancellationToken);
        }
        catch { }
    }
}
