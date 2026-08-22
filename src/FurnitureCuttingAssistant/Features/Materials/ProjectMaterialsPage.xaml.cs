namespace FurnitureCuttingAssistant.Features.Materials;

public partial class ProjectMaterialsPage : ContentPage, IQueryAttributable
{
    private readonly ProjectMaterialsViewModel viewModel;
    public ProjectMaterialsPage(ProjectMaterialsViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _ = viewModel.InitializeAsync(query.TryGetValue("projectId", out var value) ? value?.ToString() : null);
    protected override void OnAppearing() { base.OnAppearing(); _ = viewModel.LoadAsync(); }
}
