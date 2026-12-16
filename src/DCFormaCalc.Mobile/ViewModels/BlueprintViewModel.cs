using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DCFormaCalc.Mobile.Models;
using DCFormaCalc.Mobile.Services.Api;

namespace DCFormaCalc.Mobile.ViewModels;

[QueryProperty(nameof(KitchenId), "kitchenId")]
public sealed partial class BlueprintViewModel(IApiClient apiClient) : ObservableObject
{
    [ObservableProperty] private string _kitchenId = string.Empty;
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private BlueprintDto? _blueprint;
    [ObservableProperty] private string? _svgContent;
    [ObservableProperty] private string? _threeJsScene;
    [ObservableProperty] private bool _show3D = false;

    async partial void OnKitchenIdChanged(string value)
    {
        if (Guid.TryParse(value, out Guid id))
        {
            await LoadBlueprintAsync(id);
        }
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        if (Guid.TryParse(KitchenId, out Guid id))
        {
            await LoadBlueprintAsync(id);
        }
    }

    [RelayCommand]
    private async Task LoadBlueprintAsync(Guid id)
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            StatusMessage = "Generating blueprint...";

            var request = new GenerateBlueprintRequest(Guid.Empty); // Use default construction rule
            ApiResult<BlueprintDto> result = await apiClient.GenerateBlueprintAsync(id, request);
            
            if (!result.Succeeded || result.Data is null)
            {
                StatusMessage = result.Error ?? "Could not generate blueprint.";
                return;
            }

            Blueprint = result.Data;
            StatusMessage = "Blueprint generated. Loading SVG...";

            // Load SVG
            var svgResult = await apiClient.GetBlueprintSvgAsync(id);
            if (svgResult.Succeeded && svgResult.Data is not null)
            {
                SvgContent = svgResult.Data;
            }

            // Load 3D scene
            var threeJsResult = await apiClient.GetBlueprintThreeJsAsync(id);
            if (threeJsResult.Succeeded && threeJsResult.Data is not null)
            {
                ThreeJsScene = threeJsResult.Data;
            }

            StatusMessage = string.Empty;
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
    private void ToggleView()
    {
        Show3D = !Show3D;
    }

    [RelayCommand]
    private Task GoBackAsync() => Shell.Current.GoToAsync("..");
}