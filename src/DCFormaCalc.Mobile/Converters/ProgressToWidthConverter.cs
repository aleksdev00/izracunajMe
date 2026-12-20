using System.Globalization;

namespace DCFormaCalc.Mobile.Converters;

public sealed class ProgressToWidthConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double progress && parameter is string paramString && double.TryParse(paramString, out double maxWidth))
        {
            return Math.Max(0, Math.Min(maxWidth, progress * maxWidth));
        }
        if (value is double progress2)
        {
            // Default to 300px max width if no parameter
            return Math.Max(0, Math.Min(300, progress2 * 300));
        }
        return 0;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}