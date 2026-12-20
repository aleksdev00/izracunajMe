using DCFormaCalc.Mobile.ViewModels;

namespace DCFormaCalc.Mobile.Views;

public partial class CutListPage : ContentPage
{
    public CutListPage(CutListViewModel viewModel)
    {
        InitializeComponent();
        viewModel.InitializeSelections();
        BindingContext = viewModel;
    }
}
