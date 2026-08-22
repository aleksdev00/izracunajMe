namespace FurnitureCuttingAssistant.Features.FinalPartsList;

public partial class FinalPartsListPage : ContentPage, IQueryAttributable
{
    private readonly FinalPartsListViewModel viewModel;
    public FinalPartsListPage(FinalPartsListViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _ = viewModel.InitializeAsync(query.TryGetValue("projectId", out var value) ? value?.ToString() : null);
    protected override void OnAppearing() { base.OnAppearing(); _ = viewModel.LoadAsync(); }
}
