using FurnitureCuttingAssistant.Services.Updates;

namespace FurnitureCuttingAssistant.Services;

public interface ISettingsPlatformService
{
    Task ShareFileAsync(string path, CancellationToken cancellationToken = default);
    Task<string?> PickBackupAsync(CancellationToken cancellationToken = default);
    Task<bool> ConfirmRestoreAsync();
    Task ShowMessageAsync(string title, string message, string cancel = "U redu");
    Task<bool> ShowUpdateAsync(string version, string? releaseNotes);
    Task DownloadAndInstallUpdateAsync(UpdateCheckResult update, CancellationToken cancellationToken = default);
    Task ResetAfterRestoreAsync();
}

#if ANDROID
public sealed class MauiSettingsPlatformService(IUpdateService updates, IAppUpdateInstaller installer) : ISettingsPlatformService
{
    public Task ShareFileAsync(string path, CancellationToken cancellationToken = default) =>
        Share.Default.RequestAsync(new ShareFileRequest { Title = "Sačuvaj rezervnu kopiju", File = new ShareFile(path) });
    public async Task<string?> PickBackupAsync(CancellationToken cancellationToken = default)
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Izaberi rezervnu kopiju" });
        return result?.FullPath;
    }
    public Task<bool> ConfirmRestoreAsync() => Shell.Current.DisplayAlertAsync("Vrati rezervnu kopiju?", "Trenutni podaci na ovom uređaju biće zamenjeni podacima iz rezervne kopije.", "Vrati podatke", "Otkaži");
    public Task ShowMessageAsync(string title, string message, string cancel = "U redu") => Shell.Current.DisplayAlertAsync(title, message, cancel);
    public Task<bool> ShowUpdateAsync(string version, string? releaseNotes) => MainThread.InvokeOnMainThreadAsync(() =>
        Shell.Current.DisplayAlertAsync(
            "Dostupna je nova verzija", string.IsNullOrWhiteSpace(releaseNotes) ? $"Verzija {version}" : $"Verzija {version}\n\n{releaseNotes}", "Ažuriraj", "Kasnije"));
    public async Task DownloadAndInstallUpdateAsync(UpdateCheckResult update, CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await updates.DownloadAndInstallAsync(update, cancellationToken: cancellationToken);
            if (status == UpdateInstallStatus.UnknownSourcesPermissionRequired && await Shell.Current.DisplayAlertAsync(
                "Dozvola je potrebna", "Da bi Izračunaj me mogao da instalira ažuriranje, dozvoli instaliranje aplikacija iz ovog izvora.", "Otvori podešavanja", "Kasnije"))
                await installer.OpenUnknownSourcesSettingsAsync(cancellationToken);
        }
        catch (UpdateHashMismatchException) { await ShowMessageAsync("Ažuriranje", "Ažuriranje nije moguće potvrditi.\nPokušaj ponovo."); }
        catch { await ShowMessageAsync("Ažuriranje", "Ažuriranje nije moguće preuzeti.\nPokušaj ponovo."); }
    }
    public Task ResetAfterRestoreAsync() => Shell.Current.GoToAsync("//projects");
}
#endif
