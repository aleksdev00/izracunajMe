using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Navigation;
using Microsoft.Extensions.Logging;

namespace FurnitureCuttingAssistant.Features.FinalPartsList;

public partial class FinalPartsListViewModel(
    IFinalPartsListService finalParts,
    IProjectProductionSummaryService productionSummary,
    IPdfExportService pdfExport,
    IDocumentProfileService documentProfile,
    IAppNavigationService navigation,
    ILogger<FinalPartsListViewModel> logger) : ObservableObject
{
    private Guid projectId;
    private FurnitureCuttingAssistant.Core.Application.Models.FinalPartsList? composedList;
    [ObservableProperty] private string projectName = string.Empty;
    [ObservableProperty] private string elementCountText = "0 elemenata";
    [ObservableProperty] private string distinctPartCountText = "0 različitih delova";
    [ObservableProperty] private string totalPieceCountText = "0 komada ukupno";
    [ObservableProperty] private bool hasParts;
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isLoading = true;
    [ObservableProperty] private bool isNotFound;
    [ObservableProperty] private string? errorMessage;
    public ObservableCollection<FinalMaterialGroupModel> MaterialGroups { get; } = [];
    public bool HasContent => !IsLoading && !IsNotFound;
    public bool IsEmpty => HasContent && !HasParts;

    partial void OnIsLoadingChanged(bool value) { OnPropertyChanged(nameof(HasContent)); OnPropertyChanged(nameof(IsEmpty)); }
    partial void OnIsNotFoundChanged(bool value) { OnPropertyChanged(nameof(HasContent)); OnPropertyChanged(nameof(IsEmpty)); }
    partial void OnHasPartsChanged(bool value) => OnPropertyChanged(nameof(IsEmpty));

    public async Task InitializeAsync(string? id)
    {
        if (!Guid.TryParse(id, out projectId)) { await ShowNotFoundAsync(); return; }
        await LoadAsync();
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy || projectId == Guid.Empty) return;
        IsBusy = true; IsLoading = MaterialGroups.Count == 0; ErrorMessage = null;
        try
        {
            var list = await finalParts.ComposeAsync(projectId);
            if (list is null) { await ShowNotFoundAsync(); return; }
            composedList = list;
            ProjectName = list.ProjectName;
            ElementCountText = list.ElementCount == 1 ? "1 element" : $"{list.ElementCount} elemenata";
            DistinctPartCountText = list.DistinctPartCount == 1 ? "1 različit deo" : $"{list.DistinctPartCount} različitih delova";
            TotalPieceCountText = list.TotalPieceCount == 1 ? "1 komad ukupno" : $"{list.TotalPieceCount} komada ukupno";
            MaterialGroups.Clear();
            foreach (var group in list.MaterialGroups) MaterialGroups.Add(FinalMaterialGroupModel.From(group));
            HasParts = list.DistinctPartCount > 0; IsNotFound = false;
        }
        catch { ErrorMessage = "Lista delova nije učitana. Pokušaj ponovo."; }
        finally { IsBusy = false; IsLoading = false; OnPropertyChanged(nameof(HasContent)); OnPropertyChanged(nameof(IsEmpty)); }
    }

    [RelayCommand] private Task EditPartAsync(Guid partId) => navigation.GoToEditPartAsync(partId);
    [RelayCommand]
    private async Task ExportPdfAsync()
    {
        if (IsBusy) return;
        if (composedList is null || composedList.DistinctPartCount == 0)
        {
            await navigation.ShowMessageAsync("Izvoz PDF-a", "Nema delova za izvoz.");
            return;
        }

        IsBusy = true;
        try
        {
            var profile = documentProfile.Get();
            if (string.IsNullOrWhiteSpace(profile.DocumentDisplayName))
            {
                var enteredName = await navigation.PromptForDocumentDisplayNameAsync();
                if (string.IsNullOrWhiteSpace(enteredName)) return;
                profile = profile with { DocumentDisplayName = enteredName.Trim() };
                documentProfile.Save(profile);
            }
            var summary = await productionSummary.GetAsync(composedList.ProjectId);
            if (summary is null) throw new InvalidOperationException("Production summary is unavailable.");
            var path = await pdfExport.ExportAsync(composedList, summary, profile, FileSystem.CacheDirectory);
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = $"Lista delova — {composedList.ProjectName}",
                File = new ShareFile(path, "application/pdf")
            });
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "PDF export/share failed for project {ProjectId}", projectId);
            await navigation.ShowMessageAsync("Izvoz PDF-a", "PDF nije moguće napraviti.\nPokušaj ponovo.");
        }
        finally { IsBusy = false; }
    }
    [RelayCommand] private Task BackAsync() => navigation.GoBackAsync();
    private async Task ShowNotFoundAsync()
    {
        IsNotFound = true; IsLoading = false; ErrorMessage = "Projekat više ne postoji.";
        await navigation.ShowMessageAsync("Lista delova", "Projekat više ne postoji.");
        await navigation.GoToProjectsAsync();
    }
}
