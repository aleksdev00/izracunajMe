using Microsoft.Extensions.DependencyInjection;

namespace FurnitureCuttingAssistant;

public partial class App : Application
{
	private readonly AppShell appShell;

	public App(AppShell appShell, Data.Database.IDatabaseService databaseService, Microsoft.Extensions.Logging.ILogger<App> logger)
	{
		InitializeComponent();
		this.appShell = appShell;
		try
		{
			databaseService.InitializeAsync().GetAwaiter().GetResult();
		}
		catch (Exception exception)
		{
			Microsoft.Extensions.Logging.LoggerExtensions.LogCritical(logger, exception, "Application startup stopped because database initialization failed.");
			throw;
		}
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(appShell);
	}
}
