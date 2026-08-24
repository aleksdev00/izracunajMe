namespace FurnitureCuttingAssistant;

public partial class AppShell : Shell
{
    private bool allowUnsavedNavigationOnce;
    public AppShell(Features.Projects.ProjectsPage projectsPage, Features.Materials.MaterialCatalogPage materialsPage, Features.Settings.SettingsPage settingsPage)
    {
        InitializeComponent();
        ProjectsContent.Content = projectsPage;
        MaterialsContent.Content = materialsPage;
        SettingsContent.Content = settingsPage;
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.NewProject, typeof(Features.Projects.NewProjectPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.ProjectDetails, typeof(Features.Projects.ProjectDetailsPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.ProjectMaterials, typeof(Features.Materials.ProjectMaterialsPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.MaterialCatalog, typeof(Features.Materials.MaterialCatalogPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.NewMaterial, typeof(Features.Materials.MaterialEditorPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.NewElement, typeof(Features.Elements.ElementEditorPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.EditElement, typeof(Features.Elements.ElementEditorPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.ElementDetails, typeof(Features.Elements.ElementDetailsPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.NewPart, typeof(Features.Parts.PartEditorPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.EditPart, typeof(Features.Parts.PartEditorPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.EdgeBanding, typeof(Features.EdgeBanding.EdgeBandingPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.NewEdgeBand, typeof(Features.EdgeBanding.EdgeBandEditorPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.FinalPartsList, typeof(Features.FinalPartsList.FinalPartsListPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.ProductionOverview, typeof(Features.ProductionOverview.ProductionOverviewPage));
        Navigating += OnNavigating;
    }

    private async void OnNavigating(object? sender, ShellNavigatingEventArgs args)
    {
        if (allowUnsavedNavigationOnce) { allowUnsavedNavigationOnce = false; return; }
        if (!args.CanCancel || CurrentPage?.BindingContext is not Features.Shared.Presentation.IUnsavedChanges editor || !editor.HasUnsavedChanges)
            return;
        args.Cancel();
        if (editor.IsCriticalOperationInProgress) return;
        var leave = await DisplayAlertAsync("Izmene nisu sačuvane.", "Želite li da izađete bez čuvanja?", "Izađi bez čuvanja", "Ostani");
        if (leave) { allowUnsavedNavigationOnce = true; await GoToAsync(args.Target.Location); }
    }

}
