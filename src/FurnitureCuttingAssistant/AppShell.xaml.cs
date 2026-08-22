namespace FurnitureCuttingAssistant;

public partial class AppShell : Shell
{
    public AppShell(Features.Projects.ProjectsPage projectsPage)
    {
        InitializeComponent();
        ProjectsContent.Content = projectsPage;
        MaterialsContent.Content = new PlaceholderPage("Materijali", "Upravljanje materijalima biće dostupno u sledećoj fazi.");
        SettingsContent.Content = new PlaceholderPage("Podešavanja", "Podešavanja će biti dostupna u kasnijoj fazi.");
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.NewProject, typeof(Features.Projects.NewProjectPage));
        Routing.RegisterRoute(global::FurnitureCuttingAssistant.Navigation.NavigationRoutes.ProjectDetails, typeof(Features.Projects.ProjectDetailsPage));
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
