using Microsoft.Extensions.DependencyInjection;

namespace FurnitureCuttingAssistant;

public partial class App : Application
{
	private readonly AppShell appShell;
	private readonly Services.Updates.IAutomaticUpdateCoordinator automaticUpdates;

	public App(IServiceProvider serviceProvider, Data.Database.IDatabaseService databaseService, Data.Seed.ICatalogSeedService catalogSeedService, Services.Updates.IAutomaticUpdateCoordinator automaticUpdates, Microsoft.Extensions.Logging.ILogger<App> logger)
	{
		InitializeComponent();
		appShell = serviceProvider.GetRequiredService<AppShell>();
		this.automaticUpdates = automaticUpdates;
		try
		{
			databaseService.InitializeAsync().GetAwaiter().GetResult();
		}
		catch (Exception exception)
		{
			Microsoft.Extensions.Logging.LoggerExtensions.LogCritical(logger, exception, "Application startup stopped because database initialization failed.");
			throw;
		}

		try
		{
			catalogSeedService.SeedAsync().GetAwaiter().GetResult();
		}
		catch (Exception exception)
		{
			Microsoft.Extensions.Logging.LoggerExtensions.LogError(logger, exception, "The optional local starter catalog could not be seeded; startup will continue.");
		}
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(appShell);
		MainThread.BeginInvokeOnMainThread(async () =>
		{
			await Task.Yield();
			await automaticUpdates.CheckOnceAsync();
		});
		return window;
	}
}
