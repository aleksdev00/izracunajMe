using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DCFormaCalc.Mobile.Models;
using DCFormaCalc.Mobile.Services.Api;

namespace DCFormaCalc.Mobile.ViewModels;

[QueryProperty(nameof(ProjectId), "projectId")]
public sealed partial class ProjectDetailViewModel(IApiClient apiClient) : ObservableObject
{
    [ObservableProperty] private string _projectId = string.Empty;
    [ObservableProperty] private ProjectSummaryDto? _project;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;

    async partial void OnProjectIdChanged(string value)
    {
        if (Guid.TryParse(value, out Guid id))
        {
            await LoadAsync(id);
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (Guid.TryParse(ProjectId, out Guid id))
        {
            await LoadAsync(id);
        }
    }

    private async Task LoadAsync(Guid id)
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Loading project...";

            ApiResult<ProjectSummaryDto> result = await apiClient.GetProjectByIdAsync(id);
            if (!result.Succeeded || result.Data is null)
            {
                StatusMessage = result.Error ?? "Could not load project.";
                return;
            }

            Project = result.Data;
            StatusMessage = string.Empty;
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private Task GoBackAsync() => Shell.Current.GoToAsync("..");

    [RelayCommand]
    private async Task OpenBlueprintAsync()
    {
        if (Project is null) return;

        // Get the first kitchen for this project
        var kitchensResult = await apiClient.GetKitchensAsync(Project.Id);
        if (kitchensResult.Succeeded && kitchensResult.Data is not null && kitchensResult.Data.Count > 0)
        {
            var kitchen = kitchensResult.Data[0];
            await Shell.Current.GoToAsync($"BlueprintPage?kitchenId={kitchen.Id}");
        }
        else
        {
            StatusMessage = "No kitchen found. Create one first.";
        }
    }

    [RelayCommand]
    private async Task CreateKitchenAsync()
    {
        if (Project is null) return;

        // Simple default kitchen creation for now
        var request = new CreateKitchenRequest(
            "Main Kitchen",
            4000, // Width
            3000, // Depth
            2400  // Height
        );

        IsBusy = true;
        StatusMessage = "Creating kitchen...";

        try
        {
            var result = await apiClient.CreateKitchenAsync(Project.Id, request);
            if (result.Succeeded && result.Data is not null)
            {
                StatusMessage = $"Kitchen '{result.Data.Name}' created!";
                // Navigate to blueprint
                await Shell.Current.GoToAsync($"BlueprintPage?kitchenId={result.Data.Id}");
            }
            else
            {
                StatusMessage = result.Error ?? "Failed to create kitchen.";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task OpenCutListAsync()
    {
        if (Project is null) return;

        // Get the first kitchen for this project
        var kitchensResult = await apiClient.GetKitchensAsync(Project.Id);
        if (kitchensResult.Succeeded && kitchensResult.Data is not null && kitchensResult.Data.Count > 0)
        {
            var kitchen = kitchensResult.Data[0];
            await Shell.Current.GoToAsync($"CutListPage?kitchenId={kitchen.Id}");
        }
        else
        {
            StatusMessage = "No kitchen found. Create one first.";
        }
    }
}
