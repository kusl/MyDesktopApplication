namespace MyDesktopApplication.Core.Context;

public enum CaptureStatus
{
    Captured = 0,
    NotAsked = 1,
    PermissionDenied = 2,
    ServicesDisabled = 3,
    Unavailable = 4,
    DisabledInSettings = 5,
    Offline = 6,
    Timeout = 7,
    Error = 8
}

public static class CaptureStatusExtensions
{
    public static string GetLabel(this CaptureStatus status) => status switch
    {
        CaptureStatus.Captured => "Ready",
        CaptureStatus.NotAsked => "Not asked yet",
        CaptureStatus.PermissionDenied => "Permission denied",
        CaptureStatus.ServicesDisabled => "Turned off on the device",
        CaptureStatus.Unavailable => "Not on this device",
        CaptureStatus.DisabledInSettings => "Off in this app",
        CaptureStatus.Offline => "Offline",
        CaptureStatus.Timeout => "Timed out",
        _ => "Error"
    };
}
