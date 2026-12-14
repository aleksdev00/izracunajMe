using DCFormaCalc.Mobile.Configuration;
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

        builder.Services.AddTransient<MainViewModel>();
        builder.Services.AddTransient<MainPage>();

        return builder.Build();
    }
}
