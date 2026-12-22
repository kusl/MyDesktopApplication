using Avalonia;
using Avalonia.Controls;

namespace MyDesktopApplication.Shared.Controls;

public partial class VersusPanel : Panel
{
    static VersusPanel()
    {
        AffectsMeasure<VersusPanel>(BreakpointProperty, GapProperty);
    }

    [GeneratedStyledProperty(DefaultValue = 560.0)]
    public partial double Breakpoint { get; set; }

    [GeneratedStyledProperty(DefaultValue = 14.0)]
    public partial double Gap { get; set; }

    public bool IsSideBySide(double width) => width >= Breakpoint;

    protected override Size MeasureOverride(Size availableSize)
    {
        var cell = GetCell(availableSize);
        var widest = 0.0;
        var tallest = 0.0;

        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            child.Measure(i < 2 ? cell : Size.Infinity);
            if (i >= 2)
                continue;
            widest = Math.Max(widest, child.DesiredSize.Width);
            tallest = Math.Max(tallest, child.DesiredSize.Height);
        }

        return IsSideBySide(availableSize.Width)
            ? new Size((widest * 2) + Gap, tallest)
            : new Size(widest, (tallest * 2) + Gap);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var cell = GetCell(finalSize);
        var sideBySide = IsSideBySide(finalSize.Width);

        for (var i = 0; i < Children.Count; i++)
        {
            var child = Children[i];
            if (i < 2)
            {
                var origin = sideBySide
                    ? new Point(i * (cell.Width + Gap), 0)
                    : new Point(0, i * (cell.Height + Gap));
                child.Arrange(new Rect(origin, cell));
                continue;
            }

            var size = child.DesiredSize;
            child.Arrange(new Rect(
                new Point((finalSize.Width - size.Width) / 2, (finalSize.Height - size.Height) / 2),
                size));
        }

        return finalSize;
    }

    private Size GetCell(Size size) => IsSideBySide(size.Width)
        ? new Size(Math.Max(0, (size.Width - Gap) / 2), size.Height)
        : new Size(size.Width, Math.Max(0, (size.Height - Gap) / 2));
}
