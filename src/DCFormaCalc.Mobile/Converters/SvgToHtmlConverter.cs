using System.Globalization;
using Microsoft.Maui.Controls;

namespace DCFormaCalc.Mobile.Converters;

/// <summary>
/// Converts raw SVG content to a complete HTML document for WebView display.
/// </summary>
public sealed class SvgToHtmlConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string svg || string.IsNullOrWhiteSpace(svg))
        {
            return DefaultHtml("No SVG content available");
        }

        return $$"""
            <!DOCTYPE html>
            <html>
            <head>
                <meta name="viewport" content="width=device-width, initial-scale=1.0, maximum-scale=3.0, user-scalable=yes">
                <style>
                    body { margin: 0; padding: 0; background: #fafafa; overflow: auto; }
                    svg { display: block; margin: 0 auto; background: white; box-shadow: 0 2px 8px rgba(0,0,0,0.1); }
                    .container { padding: 16px; touch-action: pan-x pan-y; }
                </style>
            </head>
            <body>
                <div class="container">{{svg}}</div>
            </body>
            </html>
            """;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

    private static string DefaultHtml(string message) => $$"""
        <!DOCTYPE html>
        <html>
        <head>
            <meta name="viewport" content="width=device-width, initial-scale=1.0">
            <style>
                body { margin: 0; padding: 20px; background: #fafafa; font-family: system-ui, sans-serif; color: #666; display: flex; align-items: center; justify-content: center; height: 100vh; }
                .message { text-align: center; }
            </style>
        </head>
        <body>
            <div class="message">{{message}}</div>
        </body>
        </html>
        """;
}