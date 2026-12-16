using DCFormaCalc.Mobile.ViewModels;

namespace DCFormaCalc.Mobile.Views;

public partial class ProjectDetailPage : ContentPage
{
    public ProjectDetailPage(ProjectDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
