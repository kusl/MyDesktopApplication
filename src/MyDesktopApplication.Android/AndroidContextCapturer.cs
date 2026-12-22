using Android.Content;
using Android.Hardware;
using Android.Locations;
using Android.Net;
using Android.OS;
using Java.Util.Functions;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Interfaces;
using Application = Android.App.Application;

namespace MyDesktopApplication.Android;

public sealed class AndroidContextCapturer : IContextCapturer
{
    private const int RotationMatrixInputs = 4;

    private static readonly TimeSpan MaxLastKnownAge = TimeSpan.FromMinutes(10);
    private static readonly SensorKind[] AllKinds = Enum.GetValues<SensorKind>();

    private readonly LocationManager? _locations = GetService<LocationManager>(Context.LocationService);
    private readonly SensorManager? _sensors = GetService<SensorManager>(Context.SensorService);
    private readonly BatteryManager? _battery = GetService<BatteryManager>(Context.BatteryService);
    private readonly ConnectivityManager? _connectivity = GetService<ConnectivityManager>(Context.ConnectivityService);

    public ContextReadiness Probe()
    {
        var sensorCount = AllKinds.Count(kind => FindSensor(kind) is not null);
        return new ContextReadiness(
            ProbeLocation(),
            sensorCount > 0 ? CaptureStatus.Captured : CaptureStatus.Unavailable,
            sensorCount,
            ReadBattery(),
            ReadNetwork());
    }

    public CaptureStatus ProbeLocation()
    {
        if (!AndroidPermissionService.HasLocation)
            return CaptureStatus.PermissionDenied;
        if (_locations is not { } manager)
            return CaptureStatus.Unavailable;
        if (OperatingSystem.IsAndroidVersionAtLeast(28) && !manager.IsLocationEnabled)
            return CaptureStatus.ServicesDisabled;
        return GetProviders(manager).Count > 0 ? CaptureStatus.Captured : CaptureStatus.ServicesDisabled;
    }

    public async Task<LocationReading> CaptureLocationAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var status = ProbeLocation();
        if (status != CaptureStatus.Captured || _locations is not { } manager)
            return LocationReading.Missing(status);

        try
        {
            var providers = GetProviders(manager);
            var fix = await GetFirstFixAsync(manager, providers, timeout, ct).ConfigureAwait(false)
                ?? GetLastKnownFix(manager, providers);
            return fix is null ? LocationReading.Missing(CaptureStatus.Timeout) : ToReading(fix);
        }
        catch (Java.Lang.SecurityException)
        {
            return LocationReading.Missing(CaptureStatus.PermissionDenied);
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or ArgumentException)
        {
            return LocationReading.Missing(CaptureStatus.Error);
        }
    }

    public async Task<IReadOnlyList<SensorReading>> CaptureSensorsAsync(TimeSpan timeout, CancellationToken ct = default)
    {
        var direct = await Task.WhenAll(AllKinds
            .Where(kind => kind != SensorKind.Orientation)
            .Select(kind => SampleAsync(kind, timeout, ct))).ConfigureAwait(false);

        var rotation = direct.First(reading => reading.Kind == SensorKind.RotationVector);
        return [.. direct.Append(DeriveOrientation(rotation)).OrderBy(reading => reading.Code)];
    }

    public BatteryReading ReadBattery()
    {
        if (_battery is not { } manager)
            return BatteryReading.Missing(CaptureStatus.Unavailable);

        try
        {
            var percent = manager.GetIntProperty((int)BatteryProperty.Capacity);
            return percent is >= 0 and <= 100
                ? new BatteryReading(CaptureStatus.Captured, percent, manager.IsCharging)
                : BatteryReading.Missing(CaptureStatus.Unavailable);
        }
        catch (Java.Lang.Exception)
        {
            return BatteryReading.Missing(CaptureStatus.Error);
        }
    }

    public NetworkReading ReadNetwork()
    {
        if (_connectivity is not { } manager)
            return NetworkReading.Missing(CaptureStatus.Unavailable);

        try
        {
            var capabilities = manager.ActiveNetwork is { } network ? manager.GetNetworkCapabilities(network) : null;
            return NetworkReading.Captured(GetKind(capabilities));
        }
        catch (Java.Lang.SecurityException)
        {
            return NetworkReading.Missing(CaptureStatus.PermissionDenied);
        }
        catch (Java.Lang.Exception)
        {
            return NetworkReading.Missing(CaptureStatus.Error);
        }
    }

    private static T? GetService<T>(string name) where T : Java.Lang.Object
        => Application.Context.GetSystemService(name) as T;

    private static NetworkKind GetKind(NetworkCapabilities? capabilities)
    {
        if (capabilities is null || !capabilities.HasCapability(NetCapability.Internet))
            return NetworkKind.Offline;
        if (capabilities.HasTransport(TransportType.Wifi))
            return NetworkKind.Wifi;
        if (capabilities.HasTransport(TransportType.Cellular))
            return NetworkKind.Cellular;
        return capabilities.HasTransport(TransportType.Ethernet) ? NetworkKind.Ethernet : NetworkKind.Other;
    }

    private static List<string> GetProviders(LocationManager manager)
    {
        List<string> candidates = [];
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            candidates.Add(LocationManager.FusedProvider);
        if (AndroidPermissionService.HasFineLocation)
            candidates.Add(LocationManager.GpsProvider);
        candidates.Add(LocationManager.NetworkProvider);

        var known = manager.AllProviders;
        return [.. candidates.Where(provider => known.Contains(provider) && manager.IsProviderEnabled(provider))];
    }

    private static async Task<Location?> GetFirstFixAsync(
        LocationManager manager,
        List<string> providers,
        TimeSpan timeout,
        CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        stop.CancelAfter(timeout);

        var pending = providers.Select(provider => RequestFixAsync(manager, provider, stop.Token)).ToList();
        try
        {
            while (pending.Count > 0)
            {
                var finished = await Task.WhenAny(pending).ConfigureAwait(false);
                pending.Remove(finished);
                if (await finished.ConfigureAwait(false) is { } fix)
                    return fix;
            }

            return null;
        }
        finally
        {
            await stop.CancelAsync().ConfigureAwait(false);
        }
    }

    private static async Task<Location?> RequestFixAsync(LocationManager manager, string provider, CancellationToken ct)
    {
        var completion = new TaskCompletionSource<Location?>(TaskCreationOptions.RunContinuationsAsynchronously);

        if (OperatingSystem.IsAndroidVersionAtLeast(30) && Application.Context.MainExecutor is { } executor)
        {
            var signal = new CancellationSignal();
            var consumer = new FixConsumer(completion);
            manager.GetCurrentLocation(provider, signal, executor, consumer);
            using (ct.Register(() => completion.TrySetResult(null)))
            {
                var fix = await completion.Task.ConfigureAwait(false);
                signal.Cancel();
                return fix;
            }
        }

        var listener = new SingleFixListener(completion);
#pragma warning disable CA1422, CS0618
        manager.RequestSingleUpdate(provider, listener, Looper.MainLooper);
#pragma warning restore CA1422, CS0618
        using (ct.Register(() => completion.TrySetResult(null)))
        {
            var fix = await completion.Task.ConfigureAwait(false);
            manager.RemoveUpdates(listener);
            return fix;
        }
    }

    private static Location? GetLastKnownFix(LocationManager manager, List<string> providers)
    {
        var oldest = DateTimeOffset.UtcNow - MaxLastKnownAge;
        return providers
            .Select(manager.GetLastKnownLocation)
            .OfType<Location>()
            .Where(fix => DateTimeOffset.FromUnixTimeMilliseconds(fix.Time) > oldest)
            .MaxBy(fix => fix.Time);
    }

    private static LocationReading ToReading(Location fix) => new(
        CaptureStatus.Captured,
        fix.Latitude,
        fix.Longitude,
        fix.HasAccuracy ? fix.Accuracy : null,
        fix.HasAltitude ? fix.Altitude : null,
        fix.HasSpeed ? fix.Speed : null,
        fix.HasBearing ? fix.Bearing : null,
        fix.Time > 0 ? DateTimeOffset.FromUnixTimeMilliseconds(fix.Time) : null,
        fix.Provider);

    private Sensor? FindSensor(SensorKind kind) => _sensors?.GetDefaultSensor(GetSensorType(kind));

    private static SensorType GetSensorType(SensorKind kind) => kind switch
    {
        SensorKind.Accelerometer => SensorType.Accelerometer,
        SensorKind.Gyroscope => SensorType.Gyroscope,
        SensorKind.Magnetometer => SensorType.MagneticField,
        SensorKind.Light => SensorType.Light,
        SensorKind.RotationVector or SensorKind.Orientation => SensorType.RotationVector,
        SensorKind.Pressure => SensorType.Pressure,
        SensorKind.StepCounter => SensorType.StepCounter,
        SensorKind.AmbientTemperature => SensorType.AmbientTemperature,
        SensorKind.RelativeHumidity => SensorType.RelativeHumidity,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    private async Task<SensorReading> SampleAsync(SensorKind kind, TimeSpan timeout, CancellationToken ct)
    {
        if (_sensors is not { } manager || FindSensor(kind) is not { } sensor)
            return SensorReading.Missing(kind, CaptureStatus.Unavailable);
        if (kind == SensorKind.StepCounter && !AndroidPermissionService.HasActivityRecognition)
            return SensorReading.Missing(kind, CaptureStatus.PermissionDenied);

        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        stop.CancelAfter(timeout);
        var listener = new OneShotSensorListener(kind);
        try
        {
            if (!manager.RegisterListener(listener, sensor, SensorDelay.Game))
                return SensorReading.Missing(kind, CaptureStatus.Error);

            using (stop.Token.Register(listener.GiveUp))
            {
                return await listener.Completion.ConfigureAwait(false)
                    ?? SensorReading.Missing(kind, CaptureStatus.Timeout);
            }
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or ArgumentException)
        {
            return SensorReading.Missing(kind, CaptureStatus.Error);
        }
        finally
        {
            manager.UnregisterListener(listener);
        }
    }

    private static SensorReading DeriveOrientation(SensorReading rotation)
    {
        if (rotation.Status != CaptureStatus.Captured || rotation.Values.Count < 3)
        {
            return SensorReading.Missing(
                SensorKind.Orientation,
                rotation.Status == CaptureStatus.Captured ? CaptureStatus.Error : rotation.Status);
        }

        var matrix = new float[9];
        SensorManager.GetRotationMatrixFromVector(matrix, [.. rotation.Values.Take(RotationMatrixInputs).Select(value => (float)value)]);
        var angles = SensorManager.GetOrientation(matrix, new float[3]) ?? [];
        double[] degrees = [.. angles.Select(angle => double.RadiansToDegrees(angle)).Where(double.IsFinite)];
        return degrees.Length == SensorKind.Orientation.GetAxisCount()
            ? SensorReading.Captured(SensorKind.Orientation, degrees, rotation.Accuracy)
            : SensorReading.Missing(SensorKind.Orientation, CaptureStatus.Error);
    }

    private sealed class FixConsumer(TaskCompletionSource<Location?> completion) : Java.Lang.Object, IConsumer
    {
        public void Accept(Java.Lang.Object? value) => completion.TrySetResult(value as Location);
    }

    private sealed class SingleFixListener(TaskCompletionSource<Location?> completion) : Java.Lang.Object, ILocationListener
    {
        public void OnLocationChanged(Location location) => completion.TrySetResult(location);

        public void OnProviderDisabled(string provider) => completion.TrySetResult(null);

        public void OnProviderEnabled(string provider)
        {
        }

        public void OnStatusChanged(string? provider, Availability status, Bundle? extras)
        {
        }
    }

    private sealed class OneShotSensorListener(SensorKind kind) : Java.Lang.Object, ISensorEventListener
    {
        private readonly TaskCompletionSource<SensorReading?> _completion =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task<SensorReading?> Completion => _completion.Task;

        public void GiveUp() => _completion.TrySetResult(null);

        public void OnAccuracyChanged(Sensor? sensor, SensorStatus accuracy)
        {
        }

        public void OnSensorChanged(SensorEvent? e)
        {
            if (e?.Values is not { } values || _completion.Task.IsCompleted)
                return;

            double[] sample = [.. values.Take(kind.GetAxisCount()).Select(value => (double)value).Where(double.IsFinite)];
            var accuracy = (int)e.Accuracy;
            _completion.TrySetResult(sample.Length == 0
                ? SensorReading.Missing(kind, CaptureStatus.Error)
                : SensorReading.Captured(kind, sample, accuracy >= 0 ? accuracy : null));
        }
    }
}
