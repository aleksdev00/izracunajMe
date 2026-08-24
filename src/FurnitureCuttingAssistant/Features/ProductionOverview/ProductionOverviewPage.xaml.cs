namespace FurnitureCuttingAssistant.Features.ProductionOverview;

public partial class ProductionOverviewPage : ContentPage, IQueryAttributable
{
    private readonly ProductionOverviewViewModel viewModel;
    public ProductionOverviewPage(ProductionOverviewViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _ = viewModel.InitializeAsync(query.TryGetValue("projectId", out var value) ? value?.ToString() : null);
    protected override void OnAppearing() { base.OnAppearing(); _ = viewModel.LoadAsync(); }
}
