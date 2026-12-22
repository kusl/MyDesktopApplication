using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Identity;
using MyDesktopApplication.Core.Interfaces;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class ContextSnapshotProviderTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    private readonly IContextCapturer _capturer = Substitute.For<IContextCapturer>();
    private readonly ICaptureConsent _consent = Substitute.For<ICaptureConsent>();
    private readonly ManualClock _clock = new(Now);
    private readonly ContextSnapshotProvider _provider;

    public ContextSnapshotProviderTests()
    {
        _consent.CaptureContextEnabled.Returns(true);
        _consent.PermissionsAsked.Returns(true);
        _capturer.ProbeLocation().Returns(CaptureStatus.Captured);
        _capturer.ReadBattery().Returns(new BatteryReading(CaptureStatus.Captured, 50, false));
        _capturer.ReadNetwork().Returns(NetworkReading.Captured(NetworkKind.Wifi));
        ReturnLocation(() => Task.FromResult(new LocationReading(CaptureStatus.Captured, 1, 2)));
        ReturnSensors(() => Task.FromResult(SensorReading.AllMissing(CaptureStatus.Unavailable)));
        _provider = new ContextSnapshotProvider(_capturer, _consent, new Uuid7Generator(_clock), _clock);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Capture_CollectsEverySource()
    {
        var snapshot = await _provider.CaptureAsync(Ct);

        Uuid7.IsValid(snapshot.Id).ShouldBeTrue();
        snapshot.CapturedAt.ShouldBe(Now);
        snapshot.Location.Latitude.ShouldBe(1);
        snapshot.Sensors.Count.ShouldBe(10);
        snapshot.Battery.Percent.ShouldBe(50);
        snapshot.Network.Kind.ShouldBe(NetworkKind.Wifi);
    }

    [Fact]
    public async Task Capture_ReadsNothing_WhenTurnedOff()
    {
        _consent.CaptureContextEnabled.Returns(false);

        var snapshot = await _provider.CaptureAsync(Ct);

        snapshot.CapturedCount.ShouldBe(0);
        snapshot.Location.Status.ShouldBe(CaptureStatus.DisabledInSettings);
        snapshot.Sensors.ShouldAllBe(sensor => sensor.Status == CaptureStatus.DisabledInSettings);
        _capturer.DidNotReceive().ReadBattery();
        _capturer.DidNotReceive().ProbeLocation();
    }

    [Theory]
    [InlineData(false, CaptureStatus.NotAsked)]
    [InlineData(true, CaptureStatus.PermissionDenied)]
    public async Task Capture_TellsNotAskedFromDenied(bool asked, CaptureStatus expected)
    {
        _consent.PermissionsAsked.Returns(asked);
        _capturer.ProbeLocation().Returns(CaptureStatus.PermissionDenied);

        var snapshot = await _provider.CaptureAsync(Ct);

        snapshot.Location.Status.ShouldBe(expected);
    }

    [Fact]
    public async Task Capture_ReusesARecentLocation()
    {
        await _provider.CaptureAsync(Ct);
        _clock.Now = Now.AddSeconds(30);

        var second = await _provider.CaptureAsync(Ct);

        second.Location.Status.ShouldBe(CaptureStatus.Captured);
        await _capturer.Received(1).CaptureLocationAsync(Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Capture_DoesNotReuseAnOldLocation()
    {
        await _provider.CaptureAsync(Ct);
        _clock.Now = Now + ContextSnapshotProvider.LocationReuseWindow;
        ReturnLocation(() => Task.FromResult(LocationReading.Missing(CaptureStatus.Timeout)));

        var second = await _provider.CaptureAsync(Ct);

        second.Location.Status.ShouldBe(CaptureStatus.Timeout);
    }

    [Fact]
    public async Task Capture_TurnsFailuresIntoStatuses()
    {
        _capturer.ProbeLocation().Returns(_ => throw new InvalidOperationException());
        _capturer.ReadBattery().Returns(_ => throw new InvalidOperationException());
        ReturnSensors(() => throw new InvalidOperationException());

        var snapshot = await _provider.CaptureAsync(Ct);

        snapshot.Location.Status.ShouldBe(CaptureStatus.Error);
        snapshot.Battery.Status.ShouldBe(CaptureStatus.Error);
        snapshot.Sensors.ShouldAllBe(sensor => sensor.Status == CaptureStatus.Error);
        snapshot.Network.Status.ShouldBe(CaptureStatus.Captured);
    }

    [Fact]
    public async Task Capture_GivesUp_WhenAskedToHurry()
    {
        using var hurry = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        ReturnLocation(() => new TaskCompletionSource<LocationReading>().Task);
        ReturnSensors(() => new TaskCompletionSource<IReadOnlyList<SensorReading>>().Task);

        var capture = _provider.CaptureAsync(hurry.Token);
        await hurry.CancelAsync();
        var snapshot = await capture;

        snapshot.Location.Status.ShouldBe(CaptureStatus.Timeout);
        snapshot.Sensors.ShouldAllBe(sensor => sensor.Status == CaptureStatus.Timeout);
    }

    [Fact]
    public async Task Capture_IsShared_WhileOneIsRunning()
    {
        var gate = new TaskCompletionSource<IReadOnlyList<SensorReading>>();
        ReturnSensors(() => gate.Task);

        var first = _provider.CaptureAsync(Ct);
        var second = _provider.CaptureAsync(Ct);
        gate.SetResult(SensorReading.AllMissing(CaptureStatus.Unavailable));

        (await second).Id.ShouldBe((await first).Id);
    }

    [Fact]
    public void Readiness_ReportsTheExactStatus()
    {
        _consent.PermissionsAsked.Returns(false);
        _capturer.Probe().Returns(new ContextReadiness(
            CaptureStatus.PermissionDenied,
            CaptureStatus.Captured,
            7,
            new BatteryReading(CaptureStatus.Captured, 50, false),
            NetworkReading.Captured(NetworkKind.Offline)));

        var readiness = _provider.GetReadiness();

        readiness.Location.ShouldBe(CaptureStatus.NotAsked);
        readiness.SensorCount.ShouldBe(7);
        readiness.Network.Kind.ShouldBe(NetworkKind.Offline);
    }

    private void ReturnLocation(Func<Task<LocationReading>> read)
        => _capturer.CaptureLocationAsync(Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>()).Returns(_ => read());

    private void ReturnSensors(Func<Task<IReadOnlyList<SensorReading>>> read)
        => _capturer.CaptureSensorsAsync(Arg.Any<TimeSpan>(), Arg.Any<CancellationToken>()).Returns(_ => read());
}
