using System.Text.Json.Serialization;

namespace MyDesktopApplication.Core.Context;

public sealed record BatteryReading
{
    [JsonConstructor]
    public BatteryReading(CaptureStatus status, int? percent = null, bool? isCharging = null)
    {
        if (status == CaptureStatus.Captured)
        {
            if (percent is not (>= 0 and <= 100))
                throw new ArgumentException("A captured battery needs a level from 0 to 100.", nameof(percent));
        }
        else
        {
            ReadingGuard.RequireEmpty(percent, isCharging);
        }

        Status = status;
        Percent = percent;
        IsCharging = isCharging;
    }

    public CaptureStatus Status { get; }
    public int? Percent { get; }
    public bool? IsCharging { get; }

    public static BatteryReading Missing(CaptureStatus status) => new(status);
}
