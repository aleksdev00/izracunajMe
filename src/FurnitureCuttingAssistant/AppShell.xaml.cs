namespace FurnitureCuttingAssistant;

public partial class AppShell : Shell
{
	public AppShell(MainPage mainPage)
	{
		InitializeComponent();
		StartupContent.Content = mainPage;
	}
}
