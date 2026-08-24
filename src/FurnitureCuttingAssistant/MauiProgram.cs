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
		builder.Services.AddSingleton<Navigation.IAppNavigationService, Navigation.ShellNavigationService>();
		builder.Services.AddSingleton<Core.Application.Calculations.IPartDimensionCalculationService, Core.Application.Calculations.PartDimensionCalculationService>();
		builder.Services.AddTransient<Features.Projects.ProjectsPage>();
		builder.Services.AddTransient<Features.Projects.ProjectsViewModel>();
		builder.Services.AddTransient<Features.Projects.NewProjectPage>();
		builder.Services.AddTransient<Features.Projects.NewProjectViewModel>();
		builder.Services.AddTransient<Features.Projects.ProjectDetailsPage>();
		builder.Services.AddTransient<Features.Projects.ProjectDetailsViewModel>();
		builder.Services.AddTransient<Features.Materials.MaterialCatalogPage>();
		builder.Services.AddTransient<Features.Materials.MaterialCatalogViewModel>();
		builder.Services.AddTransient<Features.Materials.ProjectMaterialsPage>();
		builder.Services.AddTransient<Features.Materials.ProjectMaterialsViewModel>();
		builder.Services.AddTransient<Features.Materials.MaterialEditorPage>();
		builder.Services.AddTransient<Features.Materials.MaterialEditorViewModel>();
		builder.Services.AddTransient<Features.Elements.ElementEditorPage>();
		builder.Services.AddTransient<Features.Elements.ElementEditorViewModel>();
		builder.Services.AddTransient<Features.Elements.ElementDetailsPage>();
		builder.Services.AddTransient<Features.Elements.ElementDetailsViewModel>();
		builder.Services.AddTransient<Features.Parts.PartEditorPage>();
		builder.Services.AddTransient<Features.Parts.PartEditorViewModel>();
		builder.Services.AddTransient<Features.EdgeBanding.EdgeBandingPage>();
		builder.Services.AddTransient<Features.EdgeBanding.EdgeBandingViewModel>();
		builder.Services.AddTransient<Features.EdgeBanding.EdgeBandEditorPage>();
		builder.Services.AddTransient<Features.EdgeBanding.EdgeBandEditorViewModel>();
		builder.Services.AddTransient<Features.FinalPartsList.FinalPartsListPage>();
		builder.Services.AddTransient<Features.FinalPartsList.FinalPartsListViewModel>();
		builder.Services.AddTransient<Features.ProductionOverview.ProductionOverviewPage>();
		builder.Services.AddTransient<Features.ProductionOverview.ProductionOverviewViewModel>();
		builder.Services.AddTransient<Features.Settings.SettingsPage>();
		builder.Services.AddTransient<Features.Settings.SettingsViewModel>();
		builder.Services.AddSingleton<Data.Migrations.IDatabaseMigration, Data.Migrations.Migration001InitialSchema>();
		builder.Services.AddSingleton<Data.Migrations.IDatabaseMigration, Data.Migrations.Migration002OptionalElementDepth>();
		builder.Services.AddSingleton<Data.Migrations.IDatabaseMigration, Data.Migrations.Migration003ProjectArchive>();
		builder.Services.AddSingleton<Data.Migrations.MigrationRunner>();
		builder.Services.AddSingleton<Data.Database.IDatabaseService>(services => new Data.Database.DatabaseService(
			Path.Combine(FileSystem.AppDataDirectory, Data.Database.DatabaseConstants.FileName),
			services.GetRequiredService<Data.Migrations.MigrationRunner>(),
			services.GetRequiredService<ILogger<Data.Database.DatabaseService>>()));
		builder.Services.AddSingleton<Data.Seed.ICatalogSeedService, Data.Seed.CatalogSeedService>();
		builder.Services.AddSingleton<Services.IAppVersionProvider, Services.MauiAppVersionProvider>();
		builder.Services.AddSingleton<Services.Updates.IAppUpdateInstaller, AndroidAppUpdateInstaller>();
		builder.Services.AddSingleton<Services.Backup.IBackupService>(services => new Services.Backup.BackupService(
			services.GetRequiredService<Data.Database.IDatabaseService>(),
			Path.Combine(FileSystem.CacheDirectory, "backups"),
			services.GetRequiredService<ILogger<Services.Backup.BackupService>>()));
		builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromMinutes(5) });
		builder.Services.AddSingleton<Services.Updates.IUpdateSource>(services => new Services.Updates.HttpManifestUpdateSource(
			services.GetRequiredService<HttpClient>(),
			new Uri("https://raw.githubusercontent.com/aleksdev00/dcformacalc/main/update-manifest.json")));
		builder.Services.AddSingleton<Services.Updates.IUpdateService>(services => new Services.Updates.UpdateService(
			services.GetRequiredService<Services.Updates.IUpdateSource>(),
			services.GetRequiredService<Services.IAppVersionProvider>(),
			services.GetRequiredService<HttpClient>(),
			services.GetRequiredService<Services.Updates.IAppUpdateInstaller>(),
			Path.Combine(FileSystem.CacheDirectory, "updates")));
		builder.Services.AddSingleton<Services.ISettingsPlatformService, Services.MauiSettingsPlatformService>();
		builder.Services.AddSingleton<Services.IPreferenceStore, Services.MauiPreferenceStore>();
		builder.Services.AddSingleton<Core.Application.Services.IDocumentProfileService, Services.DocumentProfileService>();
		builder.Services.AddSingleton<Services.Updates.IAutomaticUpdateCoordinator, Services.Updates.AutomaticUpdateCoordinator>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IProjectRepository, Data.Repositories.ProjectRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IFurnitureElementRepository, Data.Repositories.FurnitureElementRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IPartRepository, Data.Repositories.PartRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IMaterialRepository, Data.Repositories.MaterialRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IEdgeBandRepository, Data.Repositories.EdgeBandRepository>();
		builder.Services.AddSingleton<Core.Application.Interfaces.Persistence.IFinalPartsListRepository, Data.Repositories.FinalPartsListRepository>();
		builder.Services.AddSingleton<Core.Application.Services.IProjectService, Core.Application.Services.ProjectService>();
		builder.Services.AddSingleton<Core.Application.Services.IFurnitureElementService, Core.Application.Services.FurnitureElementService>();
		builder.Services.AddSingleton<Core.Application.Services.IPartService>(services => new Core.Application.Services.PartService(
			services.GetRequiredService<Core.Application.Interfaces.Persistence.IPartRepository>(),
			services.GetRequiredService<Core.Application.Interfaces.Persistence.IEdgeBandRepository>()));
		builder.Services.AddSingleton<Core.Application.Services.IMaterialService, Core.Application.Services.MaterialService>();
		builder.Services.AddSingleton<Core.Application.Services.IEdgeBandService, Core.Application.Services.EdgeBandService>();
		builder.Services.AddSingleton<Core.Application.Services.IFinalPartsListService, Core.Application.Services.FinalPartsListService>();
		builder.Services.AddSingleton<Core.Application.Services.IProjectProductionSummaryService, Core.Application.Services.ProjectProductionSummaryService>();
		builder.Services.AddSingleton<Core.Application.Services.IProjectProductionOverviewService, Core.Application.Services.ProjectProductionOverviewService>();
		builder.Services.AddSingleton<Services.IProjectPdfExportWorkflow, Services.ProjectPdfExportWorkflow>();
		builder.Services.AddSingleton<Core.Application.Services.IPdfExportService>(_ => new Services.PdfExportService(async cancellationToken =>
		{
			cancellationToken.ThrowIfCancellationRequested();
			await using var stream = await FileSystem.OpenAppPackageFileAsync("OpenSans-Regular.ttf");
			using var memory = new MemoryStream();
			await stream.CopyToAsync(memory, cancellationToken);
			return memory.ToArray();
		}));

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
