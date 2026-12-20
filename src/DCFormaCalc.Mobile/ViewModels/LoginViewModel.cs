using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DCFormaCalc.Mobile.Models;
using DCFormaCalc.Mobile.Services.Api;

namespace DCFormaCalc.Mobile.ViewModels;

public sealed partial class LoginViewModel(IApiClient apiClient) : ObservableObject
{
    [ObservableProperty] private string _email = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] private string _displayName = string.Empty;
    [ObservableProperty] private bool _isRegisterMode;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _errorMessage = string.Empty;

    public string ModeHeader => IsRegisterMode ? "CREATE ACCOUNT" : "SIGN IN";
    public string SubmitButtonText => IsRegisterMode ? "Register & Enter" : "Sign In";
    public string ToggleModeText => IsRegisterMode ? "Already have an account? Sign in" : "No account yet? Create one";

    partial void OnIsRegisterModeChanged(bool value)
    {
        OnPropertyChanged(nameof(ModeHeader));
        OnPropertyChanged(nameof(SubmitButtonText));
        OnPropertyChanged(nameof(ToggleModeText));
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void ToggleMode() => IsRegisterMode = !IsRegisterMode;

    [RelayCommand]
    private async Task SubmitAsync()
    {
        if (IsBusy) return;
        ErrorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrWhiteSpace(Password))
        {
            ErrorMessage = "Email and password are required.";
            return;
        }

        try
        {
            IsBusy = true;
            ApiResult<AuthResponse> result = IsRegisterMode
                ? await apiClient.RegisterAsync(new RegisterRequest(Email.Trim(), Password, string.IsNullOrWhiteSpace(DisplayName) ? Email.Split('@')[0] : DisplayName.Trim()))
                : await apiClient.LoginAsync(new LoginRequest(Email.Trim(), Password));

            if (!result.Succeeded)
            {
                ErrorMessage = result.Error ?? "Authentication failed.";
                return;
            }

            // New users get default preferences with Id == Guid.Empty until they save onboarding.
            var prefsResult = await apiClient.GetPreferencesAsync();
            if (!prefsResult.Succeeded ||
                prefsResult.Data is null ||
                prefsResult.Data.Id == Guid.Empty ||
                prefsResult.Data.Values.Count == 0)
            {
                await Shell.Current.GoToAsync("//OnboardingPage");
            }
            else
            {
                await Shell.Current.GoToAsync("//ProjectsPage");
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}
