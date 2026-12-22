namespace MyDesktopApplication.Core.Context;

internal static class ReadingGuard
{
    public static void RequireFinite(params ReadOnlySpan<double?> values)
    {
        foreach (var value in values)
        {
            if (value is { } number && !double.IsFinite(number))
                throw new ArgumentException("Readings must be finite numbers.");
        }
    }

    public static void RequireEmpty(params ReadOnlySpan<object?> values)
    {
        foreach (var value in values)
        {
            if (value is not null)
                throw new ArgumentException("Only a captured reading has values.");
        }
    }
}
