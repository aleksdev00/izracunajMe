namespace FurnitureCuttingAssistant.Features.Projects;

public partial class ProjectsPage : ContentPage
{
    private readonly ProjectsViewModel viewModel;
    public ProjectsPage(ProjectsViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    protected override void OnAppearing() { base.OnAppearing(); _ = viewModel.LoadAsync(); }
}
