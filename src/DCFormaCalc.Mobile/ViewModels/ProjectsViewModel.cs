using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DCFormaCalc.Mobile.Models;
using DCFormaCalc.Mobile.Services.Api;
using DCFormaCalc.Mobile.Services.Auth;

namespace DCFormaCalc.Mobile.ViewModels;

public sealed partial class ProjectsViewModel(
    IApiClient apiClient,
    IAuthTokenStore tokenStore) : ObservableObject
{
    public ObservableCollection<ProjectSummaryDto> Projects { get; } = [];

    [ObservableProperty] private string _newProjectName = string.Empty;
    [ObservableProperty] private string _newProjectDescription = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;

    [RelayCommand]
    public async Task LoadProjectsAsync()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            StatusMessage = string.Empty;

            ApiResult<IReadOnlyList<ProjectSummaryDto>> result = await apiClient.GetProjectsAsync();
            if (!result.Succeeded)
            {
                StatusMessage = result.Error ?? "Failed to load projects.";
                return;
            }

            Projects.Clear();
            foreach (ProjectSummaryDto project in result.Data ?? [])
            {
                Projects.Add(project);
            }

            if (Projects.Count == 0)
            {
                StatusMessage = "No projects yet. Create your first cabinetry project above.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateProjectAsync()
    {
        if (IsBusy || string.IsNullOrWhiteSpace(NewProjectName))
        {
            StatusMessage = "Project name is required.";
            return;
        }

        try
        {
            IsBusy = true;
            StatusMessage = string.Empty;

            var req = new CreateProjectRequest(
                NewProjectName.Trim(),
                string.IsNullOrWhiteSpace(NewProjectDescription) ? null : NewProjectDescription.Trim());

            ApiResult<ProjectSummaryDto> result = await apiClient.CreateProjectAsync(req);
            if (!result.Succeeded || result.Data is null)
            {
                StatusMessage = result.Error ?? "Could not create project.";
                return;
            }

            Projects.Insert(0, result.Data);
            NewProjectName = string.Empty;
            NewProjectDescription = string.Empty;
            StatusMessage = $"Created '{result.Data.Name}'.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task OpenProjectAsync(ProjectSummaryDto? project) =>
        project is null
            ? Task.CompletedTask
            : Shell.Current.GoToAsync($"ProjectDetailPage?projectId={project.Id}");

    [RelayCommand]
    private async Task LogoutAsync()
    {
        tokenStore.ClearAccessToken();
        Projects.Clear();
        await Shell.Current.GoToAsync("//LoginPage");
    }
}

