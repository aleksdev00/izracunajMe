using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Materials;

public partial class ProjectMaterialsViewModel(IMaterialService materials, IProjectService projects, IAppNavigationService navigation) : ObservableObject
{
    private Guid projectId;
    public ObservableCollection<MaterialCardModel> Items { get; } = [];
    [ObservableProperty] private string projectName = string.Empty;
    [ObservableProperty] private string countText = "0 materijala";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool hasLoaded;
    [ObservableProperty] private string? errorMessage;
    public bool IsEmpty => HasLoaded && Items.Count == 0 && string.IsNullOrEmpty(ErrorMessage);
    public bool HasItems => Items.Count > 0;

    public async Task InitializeAsync(string? id)
    {
        if (!Guid.TryParse(id, out projectId)) { await NotFoundAsync(); return; }
        await LoadAsync();
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy || projectId == Guid.Empty) return;
        IsBusy = true; ErrorMessage = null;
        try
        {
            var project = await projects.GetProjectAsync(projectId);
            if (project is null) { await NotFoundAsync(); return; }
            ProjectName = project.Name;
            Items.Clear();
            foreach (var material in await materials.GetProjectMaterialsAsync(projectId)) Items.Add(new(material, true));
            CountText = Items.Count == 1 ? "1 materijal" : $"{Items.Count} materijala";
            HasLoaded = true; NotifyState();
        }
        catch { ErrorMessage = "Materijale nije moguće učitati.\nPokušaj ponovo."; HasLoaded = true; NotifyState(); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private Task AddAsync() => navigation.GoToMaterialCatalogAsync(projectId);

    [RelayCommand]
    private async Task RemoveAsync(MaterialCardModel item)
    {
        if (IsBusy || !await navigation.ConfirmRemoveMaterialAsync(item.Name)) return;
        IsBusy = true;
        try
        {
            var result = await materials.RemoveMaterialFromProjectAsync(projectId, item.Id);
            if (result.IsSuccess || result.ErrorCode == ApplicationErrorCode.NotFound) { Items.Remove(item); CountText = Items.Count == 1 ? "1 materijal" : $"{Items.Count} materijala"; NotifyState(); }
            else await navigation.ShowMessageAsync("Uklanjanje materijala", "Materijal se koristi u delovima projekta i ne može biti uklonjen.");
        }
        catch { await navigation.ShowMessageAsync("Uklanjanje materijala", "Materijal nije uklonjen iz projekta.\nPokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    private async Task NotFoundAsync() { await navigation.ShowMessageAsync("Projekat", "Projekat više ne postoji."); await navigation.GoToProjectsAsync(); }
    private void NotifyState() { OnPropertyChanged(nameof(IsEmpty)); OnPropertyChanged(nameof(HasItems)); }
}
