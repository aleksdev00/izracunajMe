namespace FurnitureCuttingAssistant.Features.Materials;
public partial class MaterialEditorPage : ContentPage
{
    public MaterialEditorPage(MaterialEditorViewModel viewModel) { InitializeComponent(); BindingContext = viewModel; }
}
