using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace MyDesktopApplication.Shared.Controls;

public partial class VersusBadge : Control
{
    private const int Points = 12;
    private const double InnerRadiusShare = 0.78;
    private const double FontShare = 0.32;

    static VersusBadge()
    {
        IsHitTestVisibleProperty.OverrideDefaultValue<VersusBadge>(false);
        AffectsRender<VersusBadge>(FillProperty, InkProperty, RimProperty);
    }

    [GeneratedStyledProperty]
    public partial IBrush? Fill { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Ink { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? Rim { get; set; }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = Math.Min(center.X, center.Y);
        if (radius <= 0)
            return;

        context.DrawGeometry(Rim, null, CreateBurst(center, radius));
        context.DrawGeometry(Fill, null, CreateBurst(center, radius * 0.86));

        var text = new FormattedText(
            "VS",
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            new Typeface(TextElement.GetFontFamily(this), FontStyle.Italic, FontWeight.Black),
            radius * 2 * FontShare,
            Ink);
        context.DrawText(text, new Point(center.X - (text.Width / 2), center.Y - (text.Height / 2)));
    }

    private static StreamGeometry CreateBurst(Point center, double radius)
    {
        var geometry = new StreamGeometry();
        using var figure = geometry.Open();
        for (var i = 0; i < Points * 2; i++)
        {
            var angle = (Math.PI * i / Points) - (Math.PI / 2);
            var distance = i % 2 == 0 ? radius : radius * InnerRadiusShare;
            var point = new Point(center.X + (Math.Cos(angle) * distance), center.Y + (Math.Sin(angle) * distance));
            if (i == 0)
                figure.BeginFigure(point, isFilled: true);
            else
                figure.LineTo(point);
        }

        figure.EndFigure(isClosed: true);
        return geometry;
    }
}
