namespace FurnitureCuttingAssistant;

public partial class AppShell : Shell
{
    public AppShell(Features.Projects.ProjectsPage projectsPage, Features.Materials.MaterialCatalogPage materialsPage)
    {
        InitializeComponent();
        ProjectsContent.Content = projectsPage;
        MaterialsContent.Content = materialsPage;
        SettingsContent.Content = new PlaceholderPage("Podešavanja", "Podešavanja će biti dostupna u kasnijoj fazi.");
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
    }

    private sealed class PlaceholderPage : ContentPage
    {
        public PlaceholderPage(string title, string message)
        {
            Title = title;
            Content = new VerticalStackLayout
            {
                Padding = new Thickness(16, 20), Spacing = 12,
                Children =
                {
                    new Label { Text = title, Style = Application.Current?.Resources["PageTitle"] as Style },
                    new Label { Text = message, Style = Application.Current?.Resources["SecondaryBody"] as Style }
                }
            };
        }
    }
}
