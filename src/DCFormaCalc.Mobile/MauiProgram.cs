using DCFormaCalc.Mobile.Configuration;
using DCFormaCalc.Mobile.Converters;
using DCFormaCalc.Mobile.Services.Api;
using DCFormaCalc.Mobile.Services.Auth;
using DCFormaCalc.Mobile.ViewModels;
using DCFormaCalc.Mobile.Views;
using Microsoft.Extensions.Logging;

namespace DCFormaCalc.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        MauiAppBuilder builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        ApiSettings apiSettings = ApiSettings.Load();
        builder.Services.AddSingleton(apiSettings);
        builder.Services.AddSingleton<IAuthTokenStore, SecureAuthTokenStore>();

        builder.Services.AddHttpClient<IApiClient, ApiClient>(client =>
        {
            client.BaseAddress = new Uri(apiSettings.BaseUrl.TrimEnd('/'));
            client.Timeout = TimeSpan.FromSeconds(apiSettings.TimeoutSeconds > 0 ? apiSettings.TimeoutSeconds : 10);
        });

        // Register converters
        builder.Services.AddSingleton<InvertedBoolConverter>();
        builder.Services.AddSingleton<SvgToHtmlConverter>();
        builder.Services.AddSingleton<ThreeJsToHtmlConverter>();
        builder.Services.AddSingleton<BlueprintInfoConverter>();
        builder.Services.AddSingleton<NotNullConverter>();
        builder.Services.AddSingleton<NullConverter>();
        builder.Services.AddSingleton<OptimizationToItemConverter>();
        builder.Services.AddSingleton<FormatToItemConverter>();

        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MainPage>();
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<ProjectsViewModel>();
        builder.Services.AddTransient<ProjectsPage>();
        builder.Services.AddTransient<ProjectDetailViewModel>();
        builder.Services.AddTransient<ProjectDetailPage>();
        builder.Services.AddTransient<BlueprintViewModel>();
        builder.Services.AddTransient<BlueprintPage>();
        builder.Services.AddTransient<CutListViewModel>();
        builder.Services.AddTransient<CutListPage>();
        builder.Services.AddTransient<OnboardingViewModel>();
        builder.Services.AddTransient<OnboardingPage>();

        return builder.Build();
    }
}

