using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Navigation;

namespace FurnitureCuttingAssistant.Features.Projects;

public partial class ProjectsViewModel(IProjectService projects, IAppNavigationService navigation) : ObservableObject
{
    public ObservableCollection<ProjectCardModel> Items { get; } = [];

    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool hasLoaded;
    [ObservableProperty] private string? errorMessage;
    public bool IsEmpty => HasLoaded && Items.Count == 0 && string.IsNullOrEmpty(ErrorMessage);
    public bool HasProjects => Items.Count > 0;

    partial void OnHasLoadedChanged(bool value) => OnPropertyChanged(nameof(IsEmpty));
    partial void OnErrorMessageChanged(string? value) => OnPropertyChanged(nameof(IsEmpty));

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var summaries = await projects.GetProjectSummariesAsync();
            Items.Clear();
            foreach (var summary in summaries)
                Items.Add(new(summary.Project.Id, summary.Project.Name, ProjectPresentation.ElementCount(summary.ElementCount), ProjectPresentation.LastModified(summary.Project.UpdatedAt, DateTimeOffset.Now)));
            HasLoaded = true;
            NotifyCollectionState();
        }
        catch
        {
            ErrorMessage = "Projekti nisu učitani. Pokušaj ponovo.";
            HasLoaded = true;
        }
        finally { IsBusy = false; }
    }

    [RelayCommand] private Task CreateNewAsync() => navigation.GoToNewProjectAsync();
    [RelayCommand] private Task OpenAsync(ProjectCardModel item) => navigation.GoToProjectDetailsAsync(item.Id);

    [RelayCommand]
    private async Task ShowActionsAsync(ProjectCardModel item)
    {
        var action = await navigation.ShowProjectActionsAsync(item.Name);
        if (action == "Preimenuj") await RenameAsync(item);
        else if (action == "Obriši") await DeleteAsync(item);
    }

    private async Task RenameAsync(ProjectCardModel item)
    {
        string? name;
        while (true)
        {
            name = await navigation.PromptForProjectNameAsync(item.Name);
            if (name is null) return;
            name = name.Trim();
            if (name.Length > 0) break;
            await navigation.ShowMessageAsync("Preimenuj projekat", ProjectPresentation.NameRequiredMessage);
        }
        try
        {
            var current = await projects.GetProjectAsync(item.Id);
            if (current is null) { await LoadAsync(); return; }
            var result = await projects.UpdateProjectAsync(item.Id, new Project { Name = name, Note = current.Note });
            if (!result.IsSuccess)
                await navigation.ShowMessageAsync("Preimenuj projekat", ProjectPresentation.ValidationMessage(result.Errors) ?? "Projekat nije sačuvan. Pokušaj ponovo.");
            else await LoadAsync();
        }
        catch { await navigation.ShowMessageAsync("Preimenuj projekat", "Projekat nije sačuvan. Pokušaj ponovo."); }
    }

    private async Task DeleteAsync(ProjectCardModel item)
    {
        if (!await navigation.ConfirmDeleteProjectAsync(item.Name)) return;
        try
        {
            var result = await projects.DeleteProjectAsync(item.Id);
            if (!result.IsSuccess) { await navigation.ShowMessageAsync("Brisanje projekta", "Projekat nije obrisan.\nPokušaj ponovo."); return; }
            await LoadAsync();
        }
        catch { await navigation.ShowMessageAsync("Brisanje projekta", "Projekat nije obrisan.\nPokušaj ponovo."); }
    }

    private void NotifyCollectionState()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(HasProjects));
    }
}
