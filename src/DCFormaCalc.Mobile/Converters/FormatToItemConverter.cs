using System.Globalization;
using DCFormaCalc.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace DCFormaCalc.Mobile.Converters;

/// <summary>
/// Converts between ExportFormat int and ExportFormatOption record for Picker binding.
/// </summary>
public sealed class FormatToItemConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int format && parameter is CutListViewModel vm)
        {
            return vm.ExportFormats.FirstOrDefault(f => f.Value == format) ?? vm.ExportFormats[0];
        }
        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ExportFormatOption option)
        {
            return option.Value;
        }
        return 1;
    }
}