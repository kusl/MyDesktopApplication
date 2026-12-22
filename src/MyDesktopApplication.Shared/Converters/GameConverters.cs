using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared.Converters;

public sealed class ContinentBrushConverter : IValueConverter
{
    private static readonly Color Ink = Color.FromRgb(0x0D, 0x13, 0x26);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var accent = GetAccent(value as string);
        return parameter is "Hero"
            ? new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Mix(accent, Ink, 0.42), 0),
                    new GradientStop(Mix(accent, Ink, 0.78), 1)
                }
            }
            : new SolidColorBrush(accent);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    private static Color GetAccent(string? continent) => continent switch
    {
        "Africa" => Color.FromRgb(0xFF, 0xB0, 0x3A),
        "Asia" => Color.FromRgb(0xFF, 0x6B, 0x7E),
        "Europe" => Color.FromRgb(0x5B, 0xB8, 0xFF),
        "North America" => Color.FromRgb(0xA9, 0x8B, 0xFF),
        "South America" => Color.FromRgb(0x3E, 0xDC, 0x9A),
        "Oceania" => Color.FromRgb(0x37, 0xDD, 0xE0),
        _ => Color.FromRgb(0xB1, 0xBB, 0xE6)
    };

    private static Color Mix(Color from, Color to, double share) => Color.FromRgb(
        Blend(from.R, to.R, share),
        Blend(from.G, to.G, share),
        Blend(from.B, to.B, share));

    private static byte Blend(byte from, byte to, double share) => (byte)Math.Round(from + ((to - from) * share));
}

public sealed class CountryFactsConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => CountryFact.For(value as Country);

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class IconConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is string key && Application.Current is { } application
            && application.TryGetResource(key, null, out var resource)
                ? resource
                : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
