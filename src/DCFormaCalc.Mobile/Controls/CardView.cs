using Microsoft.Maui.Controls.Shapes;

namespace DCFormaCalc.Mobile.Controls;

public sealed class CardView : Border
{
    public CardView()
    {
        Stroke = Color.FromArgb("#33284A");
        StrokeThickness = 1;
        BackgroundColor = Color.FromArgb("#181226");
        Padding = new Thickness(16, 14);
        StrokeShape = new RoundRectangle { CornerRadius = 14 };
    }
}