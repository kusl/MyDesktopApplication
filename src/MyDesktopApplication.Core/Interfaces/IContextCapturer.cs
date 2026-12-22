using MyDesktopApplication.Core.Context;

namespace MyDesktopApplication.Core.Interfaces;

public interface IContextCapturer
{
    ContextReadiness Probe();
    CaptureStatus ProbeLocation();
    Task<LocationReading> CaptureLocationAsync(TimeSpan timeout, CancellationToken ct = default);
    Task<IReadOnlyList<SensorReading>> CaptureSensorsAsync(TimeSpan timeout, CancellationToken ct = default);
    BatteryReading ReadBattery();
    NetworkReading ReadNetwork();
}
