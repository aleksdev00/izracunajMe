namespace FurnitureCuttingAssistant.Features.Parts;

public partial class PartEditorPage : ContentPage, IQueryAttributable
{
    private readonly PartEditorViewModel viewModel;
    public PartEditorPage(PartEditorViewModel viewModel){InitializeComponent();BindingContext=this.viewModel=viewModel;}
    public void ApplyQueryAttributes(IDictionary<string,object> query)=>_=viewModel.InitializeAsync(
        query.TryGetValue("elementId",out var elementId)?elementId?.ToString():null,
        query.TryGetValue("partId",out var partId)?partId?.ToString():null);
    protected override void OnAppearing(){base.OnAppearing();_=viewModel.RefreshMaterialsAsync();}
}
