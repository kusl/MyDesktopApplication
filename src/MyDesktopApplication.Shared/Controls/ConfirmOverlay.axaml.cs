using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;

namespace MyDesktopApplication.Shared.Controls;

public partial class ConfirmOverlay : UserControl
{
    public ConfirmOverlay()
    {
        InitializeComponent();
    }

    [GeneratedStyledProperty]
    public partial string? Heading { get; set; }

    [GeneratedStyledProperty]
    public partial string? Message { get; set; }

    [GeneratedStyledProperty(DefaultValue = "OK")]
    public partial string? ConfirmText { get; set; }

    [GeneratedStyledProperty]
    public partial bool IsDestructive { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? ConfirmCommand { get; set; }

    [GeneratedStyledProperty]
    public partial ICommand? CancelCommand { get; set; }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && IsVisible)
            CancelButton?.Focus();
    }
}
