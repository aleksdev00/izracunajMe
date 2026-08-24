using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Services.Backup;
using FurnitureCuttingAssistant.Services.Updates;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using FurnitureCuttingAssistant.Core.Domain.Validation;

namespace FurnitureCuttingAssistant.Features.Settings;

public partial class SettingsViewModel(
    IBackupService backups,
    IUpdateService updates,
    Services.IAppVersionProvider appVersion,
    Services.ISettingsPlatformService platform,
    IDocumentProfileService documentProfile) : ObservableObject, IUnsavedChanges
{
    private readonly DirtyStateTracker dirty = CreateDirty(documentProfile.Get());
    private static DirtyStateTracker CreateDirty(DocumentProfile profile) { var x = new DirtyStateTracker(); x.Accept($"{profile.DocumentDisplayName}\u001f{(profile.PdfMeasurementUnit == PdfMeasurementUnit.Centimetres ? 0 : 1)}"); return x; }
    public bool HasUnsavedChanges => dirty.IsDirty($"{DocumentDisplayName}\u001f{PdfMeasurementUnitIndex}");
    public bool IsCriticalOperationInProgress => IsBusy;
    [ObservableProperty] private string documentDisplayName = documentProfile.Get().DocumentDisplayName;
    [ObservableProperty] private int pdfMeasurementUnitIndex = documentProfile.Get().PdfMeasurementUnit == PdfMeasurementUnit.Centimetres ? 0 : 1;
    public string VersionDisplay => $"Verzija {appVersion.Version}";
    [ObservableProperty] private bool isBusy;
    public bool IsNotBusy => !IsBusy;
    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(IsNotBusy));

    [RelayCommand]
    public async Task SaveDocumentProfileAsync()
    {
        DocumentDisplayName = DocumentDisplayName.Trim();
        if (DocumentDisplayName.Length > ProductionInputLimits.DocumentDisplayNameLength)
        { await platform.ShowMessageAsync("Podaci za dokumente", "Naziv je predugačak."); return; }
        documentProfile.Save(new DocumentProfile(DocumentDisplayName, PdfMeasurementUnitIndex == 1 ? PdfMeasurementUnit.Millimetres : PdfMeasurementUnit.Centimetres));
        dirty.Accept($"{DocumentDisplayName}\u001f{PdfMeasurementUnitIndex}");
        await platform.ShowMessageAsync("Podaci za dokumente", "Podešavanja su sačuvana.");
    }

    [RelayCommand]
    public async Task CreateBackupAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var path = await backups.CreateBackupAsync(appVersion.Version);
            await platform.ShareFileAsync(path);
        }
        catch { await platform.ShowMessageAsync("Rezervna kopija", "Rezervnu kopiju nije moguće napraviti.\nPokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task RestoreBackupAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var path = await platform.PickBackupAsync();
            if (string.IsNullOrWhiteSpace(path)) return;
            var validated = await backups.ValidateAsync(path);
            try
            {
                if (!await platform.ConfirmRestoreAsync()) return;
            }
            finally { if (File.Exists(validated.ExtractedDatabasePath)) File.Delete(validated.ExtractedDatabasePath); }
            await backups.RestoreAsync(path);
            await platform.ShowMessageAsync("Rezervna kopija", "Podaci su uspešno vraćeni.");
            await platform.ResetAfterRestoreAsync();
        }
        catch (InvalidBackupException) { await platform.ShowMessageAsync("Rezervna kopija", "Rezervna kopija nije ispravna ili nije podržana."); }
        catch { await platform.ShowMessageAsync("Rezervna kopija", "Rezervnu kopiju nije moguće vratiti.\nPokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    public async Task CheckForUpdatesAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var result = await updates.CheckAsync();
            if (!result.IsUpdateAvailable)
                await platform.ShowMessageAsync("Ažuriranja", "Koristiš najnoviju verziju.");
            else if (await platform.ShowUpdateAsync(result.LatestVersion, result.ReleaseNotes))
                await platform.DownloadAndInstallUpdateAsync(result);
        }
        catch { await platform.ShowMessageAsync("Ažuriranja", "Ažuriranja trenutno nije moguće proveriti."); }
        finally { IsBusy = false; }
    }
}
