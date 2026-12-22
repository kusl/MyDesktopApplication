using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace MyDesktopApplication.Shared.Controls;

public partial class Meter : Control
{
    static Meter()
    {
        AffectsRender<Meter>(ValueProperty, FillProperty, TrackProperty);
    }

    [GeneratedStyledProperty]
    public partial double Value { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Fill { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Track { get; set; }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = new Rect(Bounds.Size);
        var radius = bounds.Height / 2;
        context.DrawRectangle(Track, null, bounds, radius, radius);

        var share = Math.Clamp(Value, 0, 1);
        if (share > 0)
        {
            var width = Math.Max(bounds.Height, bounds.Width * share);
            context.DrawRectangle(Fill, null, bounds.WithWidth(Math.Min(width, bounds.Width)), radius, radius);
        }
    }
}
