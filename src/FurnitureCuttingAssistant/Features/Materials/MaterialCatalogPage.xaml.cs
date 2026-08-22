namespace FurnitureCuttingAssistant.Features.Materials;

public partial class MaterialCatalogPage : ContentPage, IQueryAttributable
{
    private readonly MaterialCatalogViewModel viewModel;
    private bool initialized;
    public MaterialCatalogPage(MaterialCatalogViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    public void ApplyQueryAttributes(IDictionary<string, object> query) { initialized = true; _ = viewModel.InitializeAsync(query.TryGetValue("projectId", out var value) ? value?.ToString() : null); }
    protected override void OnAppearing() { base.OnAppearing(); if (!initialized) { initialized = true; _ = viewModel.InitializeAsync(null); } else _ = viewModel.LoadAsync(); }
}
