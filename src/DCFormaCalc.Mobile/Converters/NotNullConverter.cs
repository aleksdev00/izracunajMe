using System.Globalization;
using Microsoft.Maui.Controls;

namespace DCFormaCalc.Mobile.Converters;

/// <summary>
/// Returns true if value is not null, false otherwise.
/// </summary>
public sealed class NotNullConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value != null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
}