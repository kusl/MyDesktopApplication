using System.Text.Json.Serialization;

namespace MyDesktopApplication.Core.Context;

public enum NetworkKind
{
    Offline = 0,
    Wifi = 1,
    Cellular = 2,
    Ethernet = 3,
    Other = 4
}

public sealed record NetworkReading
{
    [JsonConstructor]
    public NetworkReading(CaptureStatus status, NetworkKind? kind = null)
    {
        if ((status == CaptureStatus.Captured) != kind.HasValue)
            throw new ArgumentException("A captured network reading has a kind, and only then.", nameof(kind));

        Status = status;
        Kind = kind;
    }

    public CaptureStatus Status { get; }
    public NetworkKind? Kind { get; }

    public static NetworkReading Missing(CaptureStatus status) => new(status);

    public static NetworkReading Captured(NetworkKind kind) => new(CaptureStatus.Captured, kind);
}
