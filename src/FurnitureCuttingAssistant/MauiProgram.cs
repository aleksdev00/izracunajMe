using Microsoft.Extensions.Logging;

namespace FurnitureCuttingAssistant;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<AppShell>();
		builder.Services.AddTransient<MainPage>();
		builder.Services.AddSingleton<Data.Migrations.IDatabaseMigration, Data.Migrations.Migration001InitialSchema>();
		builder.Services.AddSingleton<Data.Migrations.MigrationRunner>();
		builder.Services.AddSingleton<Data.Database.IDatabaseService>(services => new Data.Database.DatabaseService(
			Path.Combine(FileSystem.AppDataDirectory, Data.Database.DatabaseConstants.FileName),
			services.GetRequiredService<Data.Migrations.MigrationRunner>(),
			services.GetRequiredService<ILogger<Data.Database.DatabaseService>>()));
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IProjectRepository, Data.Repositories.ProjectRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IFurnitureElementRepository, Data.Repositories.FurnitureElementRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IPartRepository, Data.Repositories.PartRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IMaterialRepository, Data.Repositories.MaterialRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IEdgeBandRepository, Data.Repositories.EdgeBandRepository>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
