namespace FurnitureCuttingAssistant.Features.Projects;
public partial class NewProjectPage : ContentPage
{
    public NewProjectPage(NewProjectViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
