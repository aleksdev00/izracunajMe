using Microsoft.Maui.Controls.Shapes;

namespace DCFormaCalc.Mobile.Controls;

public sealed class CardView : Border
{
    public CardView()
    {
        Stroke = Color.FromArgb("#2C3643");
        StrokeThickness = 1;
        BackgroundColor = Color.FromArgb("#171C23");
        Padding = new Thickness(16, 14);
        StrokeShape = new RoundRectangle { CornerRadius = 4 };
    }
}