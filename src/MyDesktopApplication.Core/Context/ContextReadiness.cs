namespace MyDesktopApplication.Core.Context;

public sealed record ContextReadiness(
    CaptureStatus Location,
    CaptureStatus Sensors,
    int SensorCount,
    BatteryReading Battery,
    NetworkReading Network);
