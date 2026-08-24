using Microsoft.Extensions.DependencyInjection;

namespace FurnitureCuttingAssistant;

public partial class App : Application
{
	private readonly AppShell appShell;
	private readonly Services.Updates.IAutomaticUpdateCoordinator automaticUpdates;
	private readonly Microsoft.Extensions.Logging.ILogger<App> logger;

	public App(IServiceProvider serviceProvider, Data.Database.IDatabaseService databaseService, Data.Seed.ICatalogSeedService catalogSeedService, Services.Updates.IAutomaticUpdateCoordinator automaticUpdates, Microsoft.Extensions.Logging.ILogger<App> logger)
	{
		InitializeComponent();
		appShell = serviceProvider.GetRequiredService<AppShell>();
		this.automaticUpdates = automaticUpdates;
		this.logger = logger;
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
		appShell.Loaded += OnShellLoaded;
		return window;

		async void OnShellLoaded(object? sender, EventArgs args)
		{
			appShell.Loaded -= OnShellLoaded;
			try
			{
				Microsoft.Extensions.Logging.LoggerExtensions.LogInformation(
					logger, "Automatic update check scheduled after the application shell loaded.");
				await automaticUpdates.CheckOnceAsync();
			}
			catch (Exception exception)
			{
				Microsoft.Extensions.Logging.LoggerExtensions.LogWarning(
					logger, exception, "Automatic update check failed after scheduling.");
			}
		}
	}
}
