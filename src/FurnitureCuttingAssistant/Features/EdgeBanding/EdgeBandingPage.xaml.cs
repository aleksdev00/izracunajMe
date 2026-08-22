namespace FurnitureCuttingAssistant.Features.EdgeBanding;
public partial class EdgeBandingPage:ContentPage,IQueryAttributable
{
    readonly EdgeBandingViewModel viewModel;public EdgeBandingPage(EdgeBandingViewModel viewModel){InitializeComponent();BindingContext=this.viewModel=viewModel;}
    public void ApplyQueryAttributes(IDictionary<string,object> query)=>_=viewModel.InitializeAsync(query.TryGetValue("partId",out var id)?id?.ToString():null);
    protected override void OnAppearing(){base.OnAppearing();_=viewModel.RefreshAsync();}
}
