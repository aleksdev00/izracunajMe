using DCFormaCalc.Mobile.ViewModels;

namespace DCFormaCalc.Mobile.Views;

public partial class BlueprintPage : ContentPage
{
    public BlueprintPage(BlueprintViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
