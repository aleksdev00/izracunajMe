using DCFormaCalc.Mobile.Views;

namespace DCFormaCalc.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(ProjectDetailPage), typeof(ProjectDetailPage));
        Routing.RegisterRoute(nameof(BlueprintPage), typeof(BlueprintPage));
        Routing.RegisterRoute(nameof(CutListPage), typeof(CutListPage));
    }
}
