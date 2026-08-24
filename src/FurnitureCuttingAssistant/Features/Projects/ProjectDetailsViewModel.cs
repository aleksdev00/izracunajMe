using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Navigation;
using FurnitureCuttingAssistant.Features.Materials;
using FurnitureCuttingAssistant.Features.Elements;
using System.Collections.ObjectModel;

namespace FurnitureCuttingAssistant.Features.Projects;

public partial class ProjectDetailsViewModel(IProjectService projects, IMaterialService materials, IFurnitureElementService elements, IProjectProductionSummaryService productionSummary, IAppNavigationService navigation) : ObservableObject
{
    private Guid projectId;
    private Project? project;
    [ObservableProperty] private string title = "Projekat";
    [ObservableProperty] private string? note;
    [ObservableProperty] private bool isArchived;
    public string ArchiveActionText => IsArchived ? "Vrati u aktivne" : "Arhiviraj projekat";
    [ObservableProperty] private string elementCountText = "0 elemenata";
    [ObservableProperty] private string materialCountText = "0 materijala u projektu";
    public ObservableCollection<MaterialCardModel> MaterialItems { get; } = [];
    public ObservableCollection<ElementCardModel> ElementItems { get; } = [];
    public ObservableCollection<MaterialUsageCardModel> MaterialUsageItems { get; } = [];
    public ObservableCollection<EdgeBandUsageCardModel> EdgeBandUsageItems { get; } = [];
    public bool HasMaterials => MaterialItems.Count > 0;
    public bool HasElements => ElementItems.Count > 0;
    public bool HasMaterialUsage => MaterialUsageItems.Count > 0;
    public bool HasEdgeBandUsage => EdgeBandUsageItems.Count > 0;
    [ObservableProperty] private bool hasNote;
    [ObservableProperty] private bool isEditingNote;
    public string NoteActionText => HasNote ? "Izmeni napomenu" : "Dodaj napomenu";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isNotFound;
    [ObservableProperty] private string? errorMessage;
    public bool HasProject => project is not null && !IsNotFound;

    partial void OnIsNotFoundChanged(bool value) => OnPropertyChanged(nameof(HasProject));
    partial void OnIsArchivedChanged(bool value) => OnPropertyChanged(nameof(ArchiveActionText));
    partial void OnHasNoteChanged(bool value) => OnPropertyChanged(nameof(NoteActionText));

    public async Task InitializeAsync(string? id)
    {
        if (!Guid.TryParse(id, out projectId)) { await ShowNotFoundAsync(); return; }
        await LoadAsync();
    }

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy || projectId == Guid.Empty) return;
        IsBusy = true; ErrorMessage = null;
        try
        {
            var summary = await projects.GetProjectSummaryAsync(projectId);
            if (summary is null) { await ShowNotFoundAsync(); return; }
            project = summary.Project; Title = project.Name; Note = project.Note; HasNote = !string.IsNullOrWhiteSpace(Note); IsArchived = project.IsArchived;
            ElementCountText = ProjectPresentation.ElementCount(summary.ElementCount); IsNotFound = false; OnPropertyChanged(nameof(HasProject));
            var projectElements = await elements.GetElementsAsync(projectId);
            ElementItems.Clear(); foreach (var element in projectElements) ElementItems.Add(ElementCardModel.From(element));
            OnPropertyChanged(nameof(HasElements));
            var assigned = await materials.GetProjectMaterialsAsync(projectId);
            MaterialItems.Clear(); foreach (var material in assigned.Take(3)) MaterialItems.Add(new(material, true));
            MaterialCountText = assigned.Count == 1 ? "1 materijal u projektu" : $"{assigned.Count} materijala u projektu";
            OnPropertyChanged(nameof(HasMaterials));
            var usage = await productionSummary.GetAsync(projectId);
            MaterialUsageItems.Clear(); EdgeBandUsageItems.Clear();
            if (usage is not null) { foreach (var item in usage.Materials) MaterialUsageItems.Add(MaterialUsageCardModel.From(item)); foreach (var item in usage.EdgeBands) EdgeBandUsageItems.Add(EdgeBandUsageCardModel.From(item)); }
            OnPropertyChanged(nameof(HasMaterialUsage)); OnPropertyChanged(nameof(HasEdgeBandUsage));
        }
        catch { ErrorMessage = "Projekat nije učitan. Pokušaj ponovo."; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void EditNote() => IsEditingNote = true;

    [RelayCommand]
    private async Task SaveNoteAsync()
    {
        if (project is null || IsBusy) return;
        IsBusy = true;
        try
        {
            var result = await projects.UpdateProjectAsync(projectId, new Project { Name = project.Name, Note = Note });
            if (result.IsSuccess) { project = result.Value; Note = project!.Note; HasNote = !string.IsNullOrWhiteSpace(Note); IsEditingNote = false; }
            else await navigation.ShowMessageAsync("Napomena", "Napomena nije sačuvana. Pokušaj ponovo.");
        }
        catch { await navigation.ShowMessageAsync("Napomena", "Napomena nije sačuvana. Pokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ToggleArchiveAsync()
    {
        if (project is null || IsBusy) return;
        if (!IsArchived && !await navigation.ConfirmArchiveProjectAsync()) return;
        IsBusy = true;
        try
        {
            var result = await projects.SetArchivedAsync(projectId, !IsArchived);
            if (result.IsSuccess) { project = result.Value; IsArchived = project!.IsArchived; }
            else await navigation.ShowMessageAsync("Projekat", "Promena arhive nije sačuvana. Pokušaj ponovo.");
        }
        catch { await navigation.ShowMessageAsync("Projekat", "Promena arhive nije sačuvana. Pokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task RenameAsync()
    {
        if (project is null || IsBusy) return;
        string? name;
        while (true)
        {
            name = await navigation.PromptForProjectNameAsync(project.Name);
            if (name is null) return;
            name = name.Trim();
            if (name.Length > 0) break;
            await navigation.ShowMessageAsync("Preimenuj projekat", ProjectPresentation.NameRequiredMessage);
        }
        IsBusy = true;
        try
        {
            var result = await projects.UpdateProjectAsync(projectId, new Project { Name = name, Note = project.Note });
            if (result.IsSuccess) { project = result.Value; Title = project!.Name; }
            else await navigation.ShowMessageAsync("Preimenuj projekat", ProjectPresentation.ValidationMessage(result.Errors) ?? "Projekat nije sačuvan. Pokušaj ponovo.");
        }
        catch { await navigation.ShowMessageAsync("Preimenuj projekat", "Projekat nije sačuvan. Pokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (project is null || IsBusy || !await navigation.ConfirmDeleteProjectAsync(project.Name)) return;
        IsBusy = true;
        try
        {
            var result = await projects.DeleteProjectAsync(projectId);
            if (result.IsSuccess) await navigation.GoToProjectsAsync();
            else await navigation.ShowMessageAsync("Brisanje projekta", "Projekat nije obrisan.\nPokušaj ponovo.");
        }
        catch { await navigation.ShowMessageAsync("Brisanje projekta", "Projekat nije obrisan.\nPokušaj ponovo."); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private Task BackAsync() => navigation.GoBackAsync();
    [RelayCommand] private Task OpenMaterialsAsync() => navigation.GoToProjectMaterialsAsync(projectId);
    [RelayCommand] private Task AddElementAsync() => navigation.GoToNewElementAsync(projectId);
    [RelayCommand] private Task OpenElementAsync(Guid id) => navigation.GoToElementDetailsAsync(id);
    [RelayCommand] private Task OpenFinalPartsListAsync() => navigation.GoToFinalPartsListAsync(projectId);
    [RelayCommand] private Task OpenProductionOverviewAsync() => navigation.GoToProductionOverviewAsync(projectId);

    private async Task ShowNotFoundAsync()
    {
        project = null; IsNotFound = true; Title = "Projekat"; ErrorMessage = "Projekat više ne postoji."; OnPropertyChanged(nameof(HasProject));
        await navigation.ShowMessageAsync("Projekat", "Projekat više ne postoji.");
        await navigation.GoToProjectsAsync();
    }
}
