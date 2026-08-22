namespace FurnitureCuttingAssistant.Features.Projects;

public partial class ProjectDetailsPage : ContentPage, IQueryAttributable
{
    private readonly ProjectDetailsViewModel viewModel;
    public ProjectDetailsPage(ProjectDetailsViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _ = viewModel.InitializeAsync(query.TryGetValue("projectId", out var value) ? value?.ToString() : null);
    protected override void OnAppearing() { base.OnAppearing(); _ = viewModel.LoadAsync(); }
}
