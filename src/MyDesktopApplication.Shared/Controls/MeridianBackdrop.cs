using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace MyDesktopApplication.Shared.Controls;

public partial class MeridianBackdrop : Control
{
    private const int Meridians = 4;
    private const int Parallels = 3;

    static MeridianBackdrop()
    {
        IsHitTestVisibleProperty.OverrideDefaultValue<MeridianBackdrop>(false);
        ClipToBoundsProperty.OverrideDefaultValue<MeridianBackdrop>(true);
        AffectsRender<MeridianBackdrop>(StrokeProperty, CenterXProperty, CenterYProperty, RadiusProperty);
    }

    [GeneratedStyledProperty]
    public partial IBrush? Stroke { get; set; }

    [GeneratedStyledProperty(DefaultValue = 0.5)]
    public partial double CenterX { get; set; }

    [GeneratedStyledProperty(DefaultValue = 0.5)]
    public partial double CenterY { get; set; }

    [GeneratedStyledProperty(DefaultValue = 0.6)]
    public partial double Radius { get; set; }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Stroke is not { } stroke || Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        var pen = new Pen(stroke, 1.25);
        var center = new Point(Bounds.Width * CenterX, Bounds.Height * CenterY);
        var radius = Math.Max(Bounds.Width, Bounds.Height) * Radius;

        context.DrawEllipse(null, pen, center, radius, radius);
        context.DrawLine(pen, center.WithY(center.Y - radius), center.WithY(center.Y + radius));
        context.DrawLine(pen, center.WithX(center.X - radius), center.WithX(center.X + radius));

        for (var i = 1; i < Meridians; i++)
            context.DrawEllipse(null, pen, center, radius * Math.Sin(Math.PI / 2 * i / Meridians), radius);

        for (var i = 1; i <= Parallels; i++)
        {
            var latitude = Math.PI / 2 * i / (Parallels + 1);
            var y = radius * Math.Sin(latitude);
            var halfWidth = radius * Math.Cos(latitude);
            context.DrawLine(pen, new Point(center.X - halfWidth, center.Y - y), new Point(center.X + halfWidth, center.Y - y));
            context.DrawLine(pen, new Point(center.X - halfWidth, center.Y + y), new Point(center.X + halfWidth, center.Y + y));
        }
    }
}
