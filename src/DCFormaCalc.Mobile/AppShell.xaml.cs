using DCFormaCalc.Mobile.Views;

namespace DCFormaCalc.Mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(ProjectDetailPage), typeof(ProjectDetailPage));
    }
}
