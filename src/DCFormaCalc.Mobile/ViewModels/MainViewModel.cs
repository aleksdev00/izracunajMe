using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DCFormaCalc.Mobile.Configuration;
using DCFormaCalc.Mobile.Services.Api;
using DCFormaCalc.Mobile.Services.Auth;

namespace DCFormaCalc.Mobile.ViewModels;

public sealed partial class MainViewModel(
    IApiClient apiClient,
    IAuthTokenStore tokenStore,
    ApiSettings apiSettings) : ObservableObject
{
    public string ApplicationTitle => "Izračunaj Me";
    public string Subtitle => "Furniture Design & Manufacturing";
    public string VersionTag => "Pilot v0.1";
    public string ApiEndpoint => apiSettings.BaseUrl;

    [ObservableProperty] private string _connectionStatus = "API Status: Not Checked";
    [ObservableProperty] private bool _isConnected;
    [ObservableProperty] private bool _isChecking;

    [RelayCommand]
    private async Task CheckApiConnectionAsync()
    {
        if (IsChecking) return;

        try
        {
            IsChecking = true;
            ConnectionStatus = "API Status: Probing endpoint...";

            ApiHealthResult result = await apiClient.CheckHealthAsync();
            IsConnected = result.IsReachable;
            ConnectionStatus = result.IsReachable
                ? $"API Status: {result.Status} ({result.Service ?? "API"})"
                : $"API Status: {result.Status} - {result.ErrorMessage ?? "Unreachable"}";
        }
        finally
        {
            IsChecking = false;
        }
    }

    [RelayCommand]
    private async Task EnterWorkspaceAsync()
    {
        string? token = await tokenStore.GetAccessTokenAsync();
        string targetRoute = string.IsNullOrWhiteSpace(token) ? "//LoginPage" : "//ProjectsPage";
        await Shell.Current.GoToAsync(targetRoute);
    }
}
