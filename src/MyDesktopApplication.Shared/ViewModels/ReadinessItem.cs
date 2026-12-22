using MyDesktopApplication.Core.Context;

namespace MyDesktopApplication.Shared.ViewModels;

public sealed record ReadinessItem(string Label, string Detail, string IconKey, CaptureStatus Status)
{
    private static readonly int KnownSensors = Enum.GetValues<SensorKind>().Length;

    public bool IsReady => Status == CaptureStatus.Captured;

    public bool NeedsAttention => Status is CaptureStatus.NotAsked or CaptureStatus.PermissionDenied
        or CaptureStatus.ServicesDisabled or CaptureStatus.Error;

    public static IReadOnlyList<ReadinessItem> From(ContextReadiness readiness) =>
    [
        new("Location", readiness.Location.GetLabel(), "IconPin", readiness.Location),
        new("Sensors", DescribeSensors(readiness), "IconPulse", readiness.Sensors),
        new("Battery", DescribeBattery(readiness.Battery), "IconBattery", readiness.Battery.Status),
        new("Network", DescribeNetwork(readiness.Network), "IconSignal", readiness.Network.Status)
    ];

    private static string DescribeSensors(ContextReadiness readiness)
        => readiness.Sensors == CaptureStatus.Captured
            ? $"{readiness.SensorCount} of {KnownSensors} available"
            : readiness.Sensors.GetLabel();

    private static string DescribeBattery(BatteryReading battery) => battery switch
    {
        { Status: not CaptureStatus.Captured } => battery.Status.GetLabel(),
        { IsCharging: true } => $"{battery.Percent}%, charging",
        _ => $"{battery.Percent}%"
    };

    private static string DescribeNetwork(NetworkReading network) => network.Kind switch
    {
        null => network.Status.GetLabel(),
        NetworkKind.Wifi => "Wi-Fi",
        NetworkKind.Other => "Connected",
        _ => network.Kind.ToString() ?? string.Empty
    };
}
