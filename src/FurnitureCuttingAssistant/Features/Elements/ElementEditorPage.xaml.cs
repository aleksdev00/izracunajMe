namespace FurnitureCuttingAssistant.Features.Elements;

public partial class ElementEditorPage : ContentPage, IQueryAttributable
{
    private readonly ElementEditorViewModel viewModel;
    public ElementEditorPage(ElementEditorViewModel viewModel) { InitializeComponent(); BindingContext = this.viewModel = viewModel; }
    public void ApplyQueryAttributes(IDictionary<string, object> query) => _ = viewModel.InitializeAsync(
        query.TryGetValue("projectId", out var projectId) ? projectId?.ToString() : null,
        query.TryGetValue("elementId", out var elementId) ? elementId?.ToString() : null);
}
