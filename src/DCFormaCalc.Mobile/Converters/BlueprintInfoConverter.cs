using System.Globalization;
using DCFormaCalc.Mobile.Models;
using Microsoft.Maui.Controls;

namespace DCFormaCalc.Mobile.Converters;

/// <summary>
/// Converts BlueprintDto to a summary string for display.
/// </summary>
public sealed class BlueprintInfoConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not BlueprintDto bp)
        {
            return "No blueprint loaded";
        }

        int wallCount = bp.Walls?.Count ?? 0;
        int openingCount = bp.Openings?.Count ?? 0;
        int cabinetCount = bp.Cabinets?.Count ?? 0;
        int dimensionCount = bp.Dimensions?.Count ?? 0;

        return $"Room: {bp.RoomWidthMm}×{bp.RoomDepthMm}×{bp.RoomHeightMm} mm | Walls: {wallCount} | Openings: {openingCount} | Cabinets: {cabinetCount} | Dimensions: {dimensionCount}";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
}