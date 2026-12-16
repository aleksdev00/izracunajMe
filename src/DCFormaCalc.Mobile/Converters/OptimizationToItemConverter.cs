using System.Globalization;
using DCFormaCalc.Mobile.ViewModels;
using Microsoft.Maui.Controls;

namespace DCFormaCalc.Mobile.Converters;

/// <summary>
/// Converts between OptimizationLevel int and OptimizationOption record for Picker binding.
/// </summary>
public sealed class OptimizationToItemConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int level && parameter is CutListViewModel vm)
        {
            return vm.OptimizationLevels.FirstOrDefault(o => o.Value == level) ?? vm.OptimizationLevels[1];
        }
        return null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is OptimizationOption option)
        {
            return option.Value;
        }
        return 1;
    }
}