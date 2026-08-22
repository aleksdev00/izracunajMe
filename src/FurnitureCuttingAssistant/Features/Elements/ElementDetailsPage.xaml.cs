namespace FurnitureCuttingAssistant.Features.Elements;

public partial class ElementDetailsPage : ContentPage, IQueryAttributable
{
    private readonly ElementDetailsViewModel viewModel;
    public ElementDetailsPage(ElementDetailsViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _ = viewModel.InitializeAsync(query.TryGetValue("elementId", out var value) ? value?.ToString() : null);
    protected override void OnAppearing() { base.OnAppearing(); _ = viewModel.LoadAsync(); }
}
