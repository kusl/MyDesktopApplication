using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace MyDesktopApplication.Shared.Views;

internal sealed class KeyboardShortcuts
{
    private readonly Func<Key, bool> _handle;
    private TopLevel? _topLevel;

    private KeyboardShortcuts(Func<Key, bool> handle) => _handle = handle;

    public static void Attach(Control view, Func<Key, bool> handle)
    {
        var shortcuts = new KeyboardShortcuts(handle);
        view.AttachedToVisualTree += (_, _) => shortcuts.Subscribe(TopLevel.GetTopLevel(view));
        view.DetachedFromVisualTree += (_, _) => shortcuts.Subscribe(null);
    }

    private void Subscribe(TopLevel? topLevel)
    {
        _topLevel?.RemoveHandler(InputElement.KeyDownEvent, OnKeyDown);
        _topLevel = topLevel;
        _topLevel?.AddHandler(InputElement.KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && e.KeyModifiers == KeyModifiers.None && _handle(e.Key))
            e.Handled = true;
    }
}
