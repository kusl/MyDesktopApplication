using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MyDesktopApplication.Shared.ViewModels;

namespace MyDesktopApplication.Shared.Views;

public partial class ShellView : UserControl
{
    private const string SilentClass = "silent";

    private TopLevel? _topLevel;

    public ShellView()
    {
        InitializeComponent();
        AddHandler(Button.ClickEvent, OnButtonClick, RoutingStrategies.Bubble);
        KeyboardShortcuts.Attach(this, key => key == Key.Escape && GoBack());
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
            _topLevel.BackRequested += OnBackRequested;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
            _topLevel.BackRequested -= OnBackRequested;
        _topLevel = null;
        base.OnDetachedFromVisualTree(e);
    }

    private bool GoBack() => DataContext is ShellViewModel shell && shell.TryGoBack();

    private void OnBackRequested(object? sender, RoutedEventArgs e)
    {
        if (GoBack())
            e.Handled = true;
    }

    private void OnButtonClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is Control source && source.Classes.Contains(SilentClass))
            return;
        (DataContext as ShellViewModel)?.OnButtonPressed();
    }
}
