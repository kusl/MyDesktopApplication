using Avalonia;
using Avalonia.Controls;

namespace MyDesktopApplication.Shared.Controls;

internal sealed class FrameLoop
{
    private const double MaxStepSeconds = 0.048;

    private readonly Visual _owner;
    private readonly Func<double, bool> _step;
    private TimeSpan? _last;
    private int _generation;

    public FrameLoop(Visual owner, Func<double, bool> step)
    {
        _owner = owner;
        _step = step;
    }

    public bool IsRunning { get; private set; }

    public bool Start()
    {
        if (IsRunning)
            return true;
        if (TopLevel.GetTopLevel(_owner) is not { } topLevel)
            return false;

        IsRunning = true;
        _last = null;
        Request(topLevel, ++_generation);
        return true;
    }

    public void Stop()
    {
        IsRunning = false;
        _generation++;
    }

    private void Request(TopLevel topLevel, int generation)
        => topLevel.RequestAnimationFrame(now => OnFrame(now, generation));

    private void OnFrame(TimeSpan now, int generation)
    {
        if (generation != _generation)
            return;

        var elapsed = _last is { } last ? (now - last).TotalSeconds : 0;
        _last = now;

        var keepGoing = _step(Math.Clamp(elapsed, 0, MaxStepSeconds));
        if (generation != _generation)
            return;

        if (keepGoing && TopLevel.GetTopLevel(_owner) is { } topLevel)
            Request(topLevel, generation);
        else
            IsRunning = false;
    }
}
