using DCFormaCalc.Mobile.ViewModels;

namespace DCFormaCalc.Mobile.Views;

public partial class MainPage : ContentPage
{
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
