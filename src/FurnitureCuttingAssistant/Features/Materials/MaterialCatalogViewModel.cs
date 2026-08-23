using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Materials;

public partial class MaterialCatalogViewModel : ObservableObject
{
    private readonly IMaterialService materials;
    private readonly IProjectService projects;
    private readonly IAppNavigationService navigation;
    private Guid? projectId;
    private CancellationTokenSource? searchDelay;
    private IReadOnlyList<MaterialCardModel> searchResults = [];
    public ObservableCollection<MaterialCardModel> Items { get; } = [];
    public IReadOnlyList<MaterialFilterOption> Filters { get; } =
    [
        new("Sve", null), new("Iverica", MaterialType.Chipboard), new("HDF / Lesonit", MaterialType.HdfHardboard),
        new("MDF", MaterialType.Mdf), new("Radna ploča", MaterialType.Worktop), new("Ostalo", MaterialType.Other)
    ];
    [ObservableProperty] private MaterialFilterOption selectedFilter;
    [ObservableProperty] private string searchText = string.Empty;
    [ObservableProperty] private string title = "Materijali";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool hasLoaded;
    [ObservableProperty] private string? errorMessage;
    public bool IsProjectMode => projectId.HasValue;
    public bool IsEmpty => HasLoaded && Items.Count == 0 && string.IsNullOrEmpty(ErrorMessage);

    public MaterialCatalogViewModel(IMaterialService materials, IProjectService projects, IAppNavigationService navigation)
    {
        this.materials = materials; this.projects = projects; this.navigation = navigation;
        selectedFilter = Filters[0];
    }

    public async Task InitializeAsync(string? id)
    {
        projectId = Guid.TryParse(id, out var parsed) ? parsed : null;
        Title = IsProjectMode ? "Dodaj materijal" : "Materijali";
        OnPropertyChanged(nameof(IsProjectMode));
        await LoadAsync();
    }

    partial void OnSearchTextChanged(string value)
    {
        searchDelay?.Cancel(); searchDelay?.Dispose(); searchDelay = new();
        _ = DebouncedSearchAsync(searchDelay.Token);
    }
    partial void OnSelectedFilterChanged(MaterialFilterOption value) => ApplyFilter();

    [RelayCommand]
    public async Task LoadAsync() => await SearchAsync();

    [RelayCommand]
    private async Task SearchAsync()
    {
        if (IsBusy) return;
        IsBusy = true; ErrorMessage = null;
        try
        {
            if (projectId.HasValue && await projects.GetProjectAsync(projectId.Value) is null)
            {
                await navigation.ShowMessageAsync("Projekat", "Projekat više ne postoji.");
                await navigation.GoToProjectsAsync(); return;
            }
            var assigned = projectId.HasValue ? (await materials.GetProjectMaterialsAsync(projectId.Value)).Select(x => x.Id).ToHashSet() : new HashSet<Guid>();
            searchResults = (await materials.SearchMaterialsAsync(SearchText)).Where(x => x.IsActive).Select(x => new MaterialCardModel(x, assigned.Contains(x.Id))).ToArray();
            HasLoaded = true; ApplyFilter();
        }
        catch { ErrorMessage = "Materijale nije moguće učitati.\nPokušaj ponovo."; HasLoaded = true; NotifyState(); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task SelectAsync(MaterialCardModel item)
    {
        if (!projectId.HasValue || item.IsAssigned || IsBusy) return;
        IsBusy = true;
        try
        {
            var result = await materials.AddMaterialToProjectAsync(projectId.Value, item.Id);
            if (result.IsSuccess || result.ErrorCode == ApplicationErrorCode.Conflict)
            {
                item.IsAssigned = true;
                await navigation.GoBackAsync();
            }
            else if (result.ErrorCode == ApplicationErrorCode.NotFound) await navigation.ShowMessageAsync("Dodavanje materijala", "Projekat ili materijal više ne postoji.");
            else await navigation.ShowMessageAsync("Dodavanje materijala", "Materijal nije dodat u projekat.\nPokušaj ponovo.");
        }
        catch { await navigation.ShowMessageAsync("Dodavanje materijala", "Materijal nije dodat u projekat.\nPokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private Task CreateAsync() => navigation.GoToNewMaterialAsync(projectId);

    private async Task DebouncedSearchAsync(CancellationToken cancellationToken)
    {
        try { await Task.Delay(200, cancellationToken); await SearchAsync(); }
        catch (OperationCanceledException) { }
    }

    private void ApplyFilter()
    {
        Items.Clear();
        foreach (var item in searchResults.Where(x => SelectedFilter?.Type is null || x.Type == SelectedFilter.Type)) Items.Add(item);
        NotifyState();
    }
    private void NotifyState() { OnPropertyChanged(nameof(IsEmpty)); }
}
