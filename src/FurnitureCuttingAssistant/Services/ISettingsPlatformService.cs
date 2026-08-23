namespace FurnitureCuttingAssistant.Services;

public interface ISettingsPlatformService
{
    Task ShareFileAsync(string path, CancellationToken cancellationToken = default);
    Task<string?> PickBackupAsync(CancellationToken cancellationToken = default);
    Task<bool> ConfirmRestoreAsync();
    Task ShowMessageAsync(string title, string message, string cancel = "U redu");
    Task<bool> ShowUpdateAsync(string version, string? releaseNotes);
    Task OpenUriAsync(Uri uri);
    Task ResetAfterRestoreAsync();
}

#if ANDROID
public sealed class MauiSettingsPlatformService : ISettingsPlatformService
{
    public Task ShareFileAsync(string path, CancellationToken cancellationToken = default) =>
        Share.Default.RequestAsync(new ShareFileRequest { Title = "Sačuvaj rezervnu kopiju", File = new ShareFile(path) });

    public async Task<string?> PickBackupAsync(CancellationToken cancellationToken = default)
    {
        var result = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Izaberi rezervnu kopiju" });
        return result?.FullPath;
    }

    public Task<bool> ConfirmRestoreAsync() => Shell.Current.DisplayAlertAsync(
        "Vrati rezervnu kopiju?",
        "Trenutni podaci na ovom uređaju biće zamenjeni podacima iz rezervne kopije.",
        "Vrati podatke", "Otkaži");

    public Task ShowMessageAsync(string title, string message, string cancel = "U redu") => Shell.Current.DisplayAlertAsync(title, message, cancel);

    public Task<bool> ShowUpdateAsync(string version, string? releaseNotes) => Shell.Current.DisplayAlertAsync(
        "Dostupna je nova verzija", string.IsNullOrWhiteSpace(releaseNotes) ? version : $"{version}\n\n{releaseNotes}", "Ažuriraj", "Kasnije");

    public Task OpenUriAsync(Uri uri) => Browser.Default.OpenAsync(uri, BrowserLaunchMode.SystemPreferred);
    public Task ResetAfterRestoreAsync() => Shell.Current.GoToAsync("//projects");
}
#endif
