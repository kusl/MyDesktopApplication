using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Core.Context;

public sealed class ContextSnapshotProvider : IContextSnapshotProvider
{
    public static readonly TimeSpan LocationReuseWindow = TimeSpan.FromMinutes(5);

    private static readonly TimeSpan LocationRefreshAge = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan PrefetchTimeout = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan LocationWait = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan SensorTimeout = TimeSpan.FromMilliseconds(800);
    private static readonly TimeSpan HardLimit = TimeSpan.FromSeconds(3);

    private readonly Lock _gate = new();
    private readonly IContextCapturer _capturer;
    private readonly ICaptureConsent _consent;
    private readonly IMonotonicIdGenerator _ids;
    private readonly TimeProvider _clock;
    private readonly IGameTelemetry? _telemetry;

    private LocationReading? _location;
    private DateTimeOffset _locationAt;
    private Task _prefetch = Task.CompletedTask;
    private Task<ContextSnapshot>? _capture;

    public ContextSnapshotProvider(
        IContextCapturer capturer,
        ICaptureConsent consent,
        IMonotonicIdGenerator ids,
        TimeProvider clock,
        IGameTelemetry? telemetry = null)
    {
        _capturer = capturer;
        _consent = consent;
        _ids = ids;
        _clock = clock;
        _telemetry = telemetry;
    }

    public void Prefetch()
    {
        if (!_consent.CaptureContextEnabled)
            return;

        lock (_gate)
        {
            if (!_prefetch.IsCompleted)
                return;
            if (_location is not null && _clock.GetUtcNow() - _locationAt < LocationRefreshAge)
                return;
            _prefetch = Task.Run(PrefetchLocationAsync);
        }
    }

    public ContextReadiness GetReadiness()
    {
        if (!_consent.CaptureContextEnabled)
        {
            return new ContextReadiness(
                CaptureStatus.DisabledInSettings,
                CaptureStatus.DisabledInSettings,
                0,
                BatteryReading.Missing(CaptureStatus.DisabledInSettings),
                NetworkReading.Missing(CaptureStatus.DisabledInSettings));
        }

        try
        {
            var readiness = _capturer.Probe();
            return readiness with { Location = WithoutPrompt(readiness.Location) };
        }
        catch (Exception)
        {
            return new ContextReadiness(
                CaptureStatus.Error,
                CaptureStatus.Error,
                0,
                BatteryReading.Missing(CaptureStatus.Error),
                NetworkReading.Missing(CaptureStatus.Error));
        }
    }

    public Task<ContextSnapshot> CaptureAsync(CancellationToken ct = default)
    {
        lock (_gate)
        {
            if (_capture is null || _capture.IsCompleted)
                _capture = Task.Run(() => CaptureCoreAsync(ct), CancellationToken.None);
            return _capture;
        }
    }

    private async Task<ContextSnapshot> CaptureCoreAsync(CancellationToken ct)
    {
        var at = _clock.GetUtcNow();
        var id = _ids.Next(at);
        if (!_consent.CaptureContextEnabled)
            return ContextSnapshot.Missing(id, at, CaptureStatus.DisabledInSettings);

        var started = _clock.GetTimestamp();
        var location = GuardAsync(() => ReadLocationAsync(ct), LocationReading.Missing, ct);
        var sensors = GuardAsync(() => _capturer.CaptureSensorsAsync(SensorTimeout, ct), SensorReading.AllMissing, ct);
        var battery = Guard(_capturer.ReadBattery, BatteryReading.Missing);
        var network = Guard(_capturer.ReadNetwork, NetworkReading.Missing);

        var snapshot = new ContextSnapshot(
            id,
            at,
            await location.ConfigureAwait(false),
            [.. (await sensors.ConfigureAwait(false)).Select(WithoutPrompt)],
            battery,
            network);

        _telemetry?.RecordContextCaptured(snapshot, _clock.GetElapsedTime(started));
        return snapshot;
    }

    private async Task<LocationReading> ReadLocationAsync(CancellationToken ct)
    {
        var status = _capturer.ProbeLocation();
        if (status != CaptureStatus.Captured)
            return LocationReading.Missing(WithoutPrompt(status));

        if (GetRecentLocation() is { } recent)
        {
            Prefetch();
            return recent;
        }

        Prefetch();
        Task pending;
        lock (_gate)
            pending = _prefetch;

        try
        {
            await pending.WaitAsync(LocationWait, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            return LocationReading.Missing(CaptureStatus.Timeout);
        }

        return GetRecentLocation() ?? LocationReading.Missing(CaptureStatus.Timeout);
    }

    private async Task PrefetchLocationAsync()
    {
        try
        {
            if (_capturer.ProbeLocation() != CaptureStatus.Captured)
                return;

            var reading = await _capturer.CaptureLocationAsync(PrefetchTimeout).ConfigureAwait(false);
            if (reading.Status != CaptureStatus.Captured)
                return;

            lock (_gate)
            {
                _location = reading;
                _locationAt = _clock.GetUtcNow();
            }
        }
        catch (Exception)
        {
            return;
        }
    }

    private LocationReading? GetRecentLocation()
    {
        lock (_gate)
            return _clock.GetUtcNow() - _locationAt < LocationReuseWindow ? _location : null;
    }

    private CaptureStatus WithoutPrompt(CaptureStatus status)
        => status == CaptureStatus.PermissionDenied && !_consent.PermissionsAsked ? CaptureStatus.NotAsked : status;

    private SensorReading WithoutPrompt(SensorReading reading)
        => reading.Status == CaptureStatus.PermissionDenied
            ? new SensorReading(reading.Code, WithoutPrompt(reading.Status))
            : reading;

    private static T Guard<T>(Func<T> read, Func<CaptureStatus, T> missing)
    {
        try
        {
            return read();
        }
        catch (Exception)
        {
            return missing(CaptureStatus.Error);
        }
    }

    private static async Task<T> GuardAsync<T>(Func<Task<T>> read, Func<CaptureStatus, T> missing, CancellationToken ct)
    {
        try
        {
            return await read().WaitAsync(HardLimit, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException)
        {
            return missing(CaptureStatus.Timeout);
        }
        catch (Exception)
        {
            return missing(CaptureStatus.Error);
        }
    }
}
