using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace MyDesktopApplication.Shared.Controls;

public partial class SwipeCard : Border
{
    public const double CommitDistance = 110;

    private const double WidthShareToCommit = 0.3;
    private const double FlingSpeed = 700;
    private const double FlingDistance = 36;
    private const double SpringStiffness = 420;
    private const double SpringDamping = 26;
    private const double CalmDamping = 42;
    private const double LaunchSpeed = 1_400;
    private const double LaunchAcceleration = 5_600;
    private const double MaxAngle = 22;
    private const double AnglePerWidth = 20;
    private const double FadeSeconds = 0.14;
    private const double SettleSeconds = 0.22;
    private const double VerticalFollow = 0.45;

    private static readonly TimeSpan FlightDeadline = TimeSpan.FromMilliseconds(700);

    private readonly FrameLoop _loop;
    private readonly ScaleTransform _scale = new(1, 1);
    private readonly RotateTransform _rotate = new();
    private readonly TranslateTransform _translate = new();

    private Phase _phase;
    private Vector _offset;
    private Vector _velocity;
    private Point _grabPoint;
    private Point _lastPoint;
    private ulong _lastTimestamp;
    private double _leverage = 1;
    private double _lift;
    private double _settle;
    private int _flight;
    private SwipeDirection _direction;

    public SwipeCard()
    {
        _loop = new FrameLoop(this, Step);
        RenderTransform = new TransformGroup { Children = { _scale, _rotate, _translate } };
        ApplyMotion();
    }

    public event EventHandler<SwipeDirection>? Committed;

    [GeneratedStyledProperty]
    public partial bool ReduceMotion { get; set; }

    [GeneratedStyledProperty]
    public partial double Progress { get; set; }

    [GeneratedStyledProperty]
    public partial double LikeOpacity { get; set; }

    [GeneratedStyledProperty]
    public partial double NopeOpacity { get; set; }

    private enum Phase
    {
        Idle,
        Dragging,
        Returning,
        Flying
    }

    public void Commit(SwipeDirection direction)
    {
        if (_phase == Phase.Flying)
            CompleteFlight();

        _direction = direction;
        _phase = Phase.Flying;
        _velocity = new Vector(
            (int)direction * Math.Max(Math.Abs(_velocity.X), LaunchSpeed),
            (_velocity.Y * 0.3) - 90);

        var flight = ++_flight;
        if (!_loop.Start())
        {
            CompleteFlight();
            return;
        }

        DispatcherTimer.RunOnce(
            () =>
            {
                if (flight == _flight)
                    CompleteFlight();
            },
            FlightDeadline);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;

        if (_phase == Phase.Flying)
            CompleteFlight();

        var point = e.GetPosition(this.GetVisualParent());
        _phase = Phase.Dragging;
        _grabPoint = point - new Vector(_offset.X, _offset.Y / VerticalFollow);
        _lastPoint = point;
        _lastTimestamp = e.Timestamp;
        _velocity = default;
        _leverage = e.GetPosition(this).Y > Bounds.Height / 2 ? -1 : 1;

        e.Pointer.Capture(this);
        e.PreventGestureRecognition();
        e.Handled = true;
        _loop.Start();
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_phase != Phase.Dragging)
            return;

        var point = e.GetPosition(this.GetVisualParent());
        if (e.Timestamp > _lastTimestamp)
        {
            var seconds = (e.Timestamp - _lastTimestamp) / 1_000.0;
            Vector latest = (point - _lastPoint) / seconds;
            _velocity = (_velocity * 0.4) + (latest * 0.6);
            _lastPoint = point;
            _lastTimestamp = e.Timestamp;
        }

        var offset = point - _grabPoint;
        _offset = new Vector(offset.X, offset.Y * VerticalFollow);
        ApplyMotion();
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_phase != Phase.Dragging)
            return;

        _phase = Phase.Returning;
        e.Pointer.Capture(null);
        e.Handled = true;

        if (ShouldCommit())
            Commit(_offset.X > 0 ? SwipeDirection.Like : SwipeDirection.Nope);
        else
            ReturnHome();
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (_phase != Phase.Dragging)
            return;

        _phase = Phase.Returning;
        ReturnHome();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CompleteFlight();
        _loop.Stop();
        Reset();
        base.OnDetachedFromVisualTree(e);
    }

    private bool ShouldCommit()
    {
        var distance = Math.Abs(_offset.X);
        if (distance >= Math.Min(CommitDistance, Bounds.Width * WidthShareToCommit))
            return true;
        return distance >= FlingDistance
            && Math.Abs(_velocity.X) >= FlingSpeed
            && Math.Sign(_velocity.X) == Math.Sign(_offset.X);
    }

    private void ReturnHome()
    {
        if (!_loop.Start())
            Reset();
    }

    private void CompleteFlight()
    {
        if (_phase != Phase.Flying)
            return;

        var direction = _direction;
        _flight++;
        Committed?.Invoke(this, direction);
        Reset();
        _settle = ReduceMotion ? 0 : 1;
        ApplyMotion();
        if (_settle > 0)
            _loop.Start();
    }

    private void Reset()
    {
        _phase = Phase.Idle;
        _offset = default;
        _velocity = default;
        _lift = 0;
        _settle = 0;
        Opacity = 1;
        ApplyMotion();
    }

    private bool Step(double seconds)
    {
        var isHeld = _phase is Phase.Dragging or Phase.Flying;
        _lift = Approach(_lift, isHeld ? 1 : 0, seconds * 7);
        _settle = Approach(_settle, 0, seconds / SettleSeconds);

        switch (_phase)
        {
            case Phase.Returning:
                Spring(seconds / 2);
                Spring(seconds / 2);
                if (_offset.Length < 0.5 && _velocity.Length < 8)
                {
                    _offset = default;
                    _velocity = default;
                    _phase = Phase.Idle;
                }

                break;

            case Phase.Flying when ReduceMotion:
                Opacity = Math.Max(0, Opacity - (seconds / FadeSeconds));
                if (Opacity <= 0)
                {
                    CompleteFlight();
                    return false;
                }

                break;

            case Phase.Flying:
                _velocity += new Vector((int)_direction * LaunchAcceleration * seconds, 0);
                _offset += _velocity * seconds;
                if (Math.Abs(_offset.X) > (Bounds.Width * 1.25) + 60)
                {
                    CompleteFlight();
                    return _settle > 0;
                }

                break;
        }

        ApplyMotion();
        return _phase != Phase.Idle || _lift > 0 || _settle > 0;
    }

    private void Spring(double seconds)
    {
        var damping = ReduceMotion ? CalmDamping : SpringDamping;
        _velocity += ((_offset * -SpringStiffness) - (_velocity * damping)) * seconds;
        _offset += _velocity * seconds;
    }

    private void ApplyMotion()
    {
        var width = Math.Max(Bounds.Width, 1);
        var pull = Math.Clamp(_offset.X / CommitDistance, -1, 1);

        _translate.X = _offset.X;
        _translate.Y = _offset.Y;
        _rotate.Angle = ReduceMotion
            ? 0
            : Math.Clamp(_offset.X / width * AnglePerWidth, -MaxAngle, MaxAngle) * _leverage;
        _scale.ScaleX = _scale.ScaleY = ReduceMotion ? 1 : 1 + (0.025 * _lift);

        BoxShadow = new BoxShadows(new BoxShadow
        {
            OffsetY = 10 + (18 * _lift),
            Blur = 26 + (34 * _lift),
            Spread = -4,
            Color = Color.FromArgb((byte)(110 + (60 * _lift)), 3, 6, 20)
        });

        LikeOpacity = Math.Max(0, pull);
        NopeOpacity = Math.Max(0, -pull);
        Progress = Math.Max(Math.Abs(pull), _settle);
    }

    private static double Approach(double value, double target, double step)
        => value < target ? Math.Min(target, value + step) : Math.Max(target, value - step);
}
