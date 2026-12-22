using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace MyDesktopApplication.Shared.Controls;

public partial class CelebrationCanvas : Control
{
    private const int SparksPerIntensity = 36;
    private const int MaxSparks = 144;
    private const double Gravity = 620;
    private const double Drag = 1.6;
    private const double PopSeconds = 0.24;
    private const double HoldSeconds = 1.0;
    private const double FadeSeconds = 0.35;
    private const double BannerFontSize = 20;
    private const double BannerPadding = 18;

    private static readonly IImmutableSolidColorBrush[] Palette =
    [
        new ImmutableSolidColorBrush(Color.FromRgb(0xFF, 0xC2, 0x3D)),
        new ImmutableSolidColorBrush(Color.FromRgb(0xFF, 0x5C, 0x77)),
        new ImmutableSolidColorBrush(Color.FromRgb(0x2F, 0xE3, 0xA0)),
        new ImmutableSolidColorBrush(Color.FromRgb(0x5B, 0xB8, 0xFF)),
        new ImmutableSolidColorBrush(Color.FromRgb(0xA9, 0x8B, 0xFF))
    ];

    private static readonly ImmutableSolidColorBrush BannerFill = new(Color.FromRgb(0xFF, 0xC2, 0x3D));
    private static readonly ImmutableSolidColorBrush BannerInk = new(Color.FromRgb(0x14, 0x1A, 0x33));

    private readonly FrameLoop _loop;
    private readonly List<Spark> _sparks = [];
    private readonly Random _random = new();
    private FormattedText? _banner;
    private Geometry? _star;
    private double _age;

    static CelebrationCanvas()
    {
        IsHitTestVisibleProperty.OverrideDefaultValue<CelebrationCanvas>(false);
    }

    public CelebrationCanvas()
    {
        _loop = new FrameLoop(this, Step);
    }

    [GeneratedStyledProperty]
    public partial bool ReduceMotion { get; set; }

    public bool IsCelebrating => _banner is not null;

    public int SparkCount => _sparks.Count;

    public void Celebrate(string message, int intensity)
    {
        _age = 0;
        _sparks.Clear();
        _banner = new FormattedText(
            message,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, FontWeight.Bold),
            BannerFontSize,
            BannerInk);

        if (!ReduceMotion)
        {
            var count = Math.Min(MaxSparks, SparksPerIntensity * Math.Max(1, intensity));
            for (var i = 0; i < count; i++)
                _sparks.Add(CreateSpark());
        }

        if (!_loop.Start())
            Clear();
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (_banner is not { } banner)
            return;

        foreach (var spark in _sparks)
            DrawSpark(context, spark);
        DrawBanner(context, banner);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _loop.Stop();
        Clear();
        base.OnDetachedFromVisualTree(e);
    }

    private Point GetOrigin() => new(Bounds.Width / 2, Bounds.Height * 0.36);

    private Spark CreateSpark()
    {
        var origin = GetOrigin();
        var angle = (_random.NextDouble() * Math.PI * 1.5) + (Math.PI * 0.75);
        var speed = 220 + (_random.NextDouble() * 460);
        return new Spark
        {
            Position = origin,
            Velocity = new Vector(Math.Cos(angle) * speed, Math.Sin(angle) * speed),
            Angle = _random.NextDouble() * Math.PI * 2,
            Spin = (_random.NextDouble() - 0.5) * 12,
            Size = 5 + (_random.NextDouble() * 7),
            Lifetime = 0.8 + (_random.NextDouble() * 0.6),
            Brush = Palette[_random.Next(Palette.Length)],
            IsStar = _random.Next(3) == 0
        };
    }

    private bool Step(double seconds)
    {
        _age += seconds;
        foreach (var spark in _sparks)
        {
            spark.Velocity = (spark.Velocity * Math.Max(0, 1 - (Drag * seconds))) + new Vector(0, Gravity * seconds);
            spark.Position += spark.Velocity * seconds;
            spark.Angle += spark.Spin * seconds;
        }

        var isAlive = _age < PopSeconds + HoldSeconds + FadeSeconds;
        if (!isAlive)
            Clear();
        InvalidateVisual();
        return isAlive;
    }

    private void Clear()
    {
        _sparks.Clear();
        _banner = null;
    }

    private void DrawSpark(DrawingContext context, Spark spark)
    {
        var alpha = Math.Clamp((spark.Lifetime - _age) / 0.35, 0, 1);
        if (alpha <= 0)
            return;

        var placement = Matrix.CreateRotation(spark.Angle)
            * Matrix.CreateTranslation(spark.Position.X, spark.Position.Y);
        using (context.PushOpacity(alpha))
        using (context.PushTransform(placement))
        {
            if (spark.IsStar)
            {
                _star ??= Geometry.Parse("M0,-1 L0.24,-0.24 L1,0 L0.24,0.24 L0,1 L-0.24,0.24 L-1,0 L-0.24,-0.24 Z");
                using (context.PushTransform(Matrix.CreateScale(spark.Size, spark.Size)))
                    context.DrawGeometry(spark.Brush, null, _star);
            }
            else
            {
                var size = new Size(spark.Size * 1.5, spark.Size * 0.7);
                context.DrawRectangle(spark.Brush, null, new Rect(new Point(-size.Width / 2, -size.Height / 2), size), 2, 2);
            }
        }
    }

    private void DrawBanner(DrawingContext context, FormattedText banner)
    {
        var fade = Math.Clamp((PopSeconds + HoldSeconds + FadeSeconds - _age) / FadeSeconds, 0, 1);
        var appear = Math.Clamp(_age / PopSeconds, 0, 1);
        var scale = ReduceMotion ? 1 : Overshoot(appear);
        var origin = GetOrigin();
        var size = new Size(banner.Width + (BannerPadding * 2), banner.Height + BannerPadding);
        var placement = Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(origin.X, origin.Y);

        using (context.PushOpacity(Math.Min(fade, appear)))
        using (context.PushTransform(placement))
        {
            var pill = new Rect(new Point(-size.Width / 2, -size.Height / 2), size);
            context.DrawRectangle(BannerFill, null, pill, size.Height / 2, size.Height / 2);
            context.DrawText(banner, new Point(-banner.Width / 2, -banner.Height / 2));
        }
    }

    private static double Overshoot(double progress)
    {
        const double tension = 1.7;
        var shifted = progress - 1;
        return 1 + ((tension + 1) * shifted * shifted * shifted) + (tension * shifted * shifted);
    }

    private sealed class Spark
    {
        public required Point Position { get; set; }
        public required Vector Velocity { get; set; }
        public required double Angle { get; set; }
        public required double Spin { get; init; }
        public required double Size { get; init; }
        public required double Lifetime { get; init; }
        public required IBrush Brush { get; init; }
        public required bool IsStar { get; init; }
    }
}
