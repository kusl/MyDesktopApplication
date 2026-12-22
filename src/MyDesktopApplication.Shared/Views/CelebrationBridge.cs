using Avalonia.Controls;
using MyDesktopApplication.Shared.Controls;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.Views;

internal sealed class CelebrationBridge
{
    private readonly CelebrationCanvas _canvas;
    private ICelebrationSource? _source;

    private CelebrationBridge(CelebrationCanvas canvas) => _canvas = canvas;

    public static void Attach(Control view, CelebrationCanvas canvas)
    {
        var bridge = new CelebrationBridge(canvas);
        view.AttachedToVisualTree += (_, _) => bridge.Follow(view.DataContext as ICelebrationSource);
        view.DetachedFromVisualTree += (_, _) => bridge.Follow(null);
        view.DataContextChanged += (_, _) => bridge.Follow(view.DataContext as ICelebrationSource);
    }

    private void Follow(ICelebrationSource? source)
    {
        if (_source is not null)
            _source.Celebrated -= OnCelebrated;
        _source = source;
        if (_source is not null)
            _source.Celebrated += OnCelebrated;
    }

    private void OnCelebrated(object? sender, Celebration celebration)
        => _canvas.Celebrate(celebration.Message, celebration.Intensity);
}
