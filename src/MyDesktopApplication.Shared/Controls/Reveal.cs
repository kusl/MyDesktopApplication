using Avalonia;
using Avalonia.Controls;

namespace MyDesktopApplication.Shared.Controls;

public partial class Reveal : Decorator
{
    private const double OpenSeconds = 0.22;

    private readonly FrameLoop _loop;
    private double _share;

    static Reveal()
    {
        ClipToBoundsProperty.OverrideDefaultValue<Reveal>(true);
    }

    public Reveal()
    {
        _loop = new FrameLoop(this, Step);
    }

    [GeneratedStyledProperty]
    public partial bool IsOpen { get; set; }

    [GeneratedStyledProperty]
    public partial bool ReduceMotion { get; set; }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (_share <= 0 || Child is null)
            return default;

        Child.Measure(availableSize.WithHeight(double.PositiveInfinity));
        return new Size(Child.DesiredSize.Width, Child.DesiredSize.Height * Ease(_share));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (_share > 0 && Child is not null)
            Child.Arrange(new Rect(0, 0, finalSize.Width, Child.DesiredSize.Height));
        return finalSize;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != IsOpenProperty)
            return;

        if (ReduceMotion || !_loop.Start())
            Jump();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Jump();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _loop.Stop();
        Jump();
        base.OnDetachedFromVisualTree(e);
    }

    private bool Step(double seconds)
    {
        var target = IsOpen ? 1.0 : 0.0;
        var change = seconds / OpenSeconds;
        _share = _share < target ? Math.Min(target, _share + change) : Math.Max(target, _share - change);
        InvalidateMeasure();
        return Math.Abs(_share - target) > double.Epsilon;
    }

    private void Jump()
    {
        _share = IsOpen ? 1 : 0;
        InvalidateMeasure();
    }

    private static double Ease(double share) => 1 - Math.Pow(1 - share, 3);
}
