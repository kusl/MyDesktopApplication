using System.Text.Json.Serialization;

namespace MyDesktopApplication.Core.Context;

public sealed record ContextSnapshot
{
    [JsonConstructor]
    public ContextSnapshot(
        Guid id,
        DateTimeOffset capturedAt,
        LocationReading? location = null,
        IReadOnlyList<SensorReading>? sensors = null,
        BatteryReading? battery = null,
        NetworkReading? network = null)
    {
        Id = id;
        CapturedAt = capturedAt.ToUniversalTime();
        Location = location ?? LocationReading.Missing(CaptureStatus.NotAsked);
        Sensors = sensors ?? [];
        Battery = battery ?? BatteryReading.Missing(CaptureStatus.NotAsked);
        Network = network ?? NetworkReading.Missing(CaptureStatus.NotAsked);
    }

    public Guid Id { get; }
    public DateTimeOffset CapturedAt { get; }
    public LocationReading Location { get; }
    public IReadOnlyList<SensorReading> Sensors { get; }
    public BatteryReading Battery { get; }
    public NetworkReading Network { get; }

    [JsonIgnore]
    public int CapturedCount
        => Sensors.Count(sensor => sensor.Status == CaptureStatus.Captured)
            + (Location.Status == CaptureStatus.Captured ? 1 : 0)
            + (Battery.Status == CaptureStatus.Captured ? 1 : 0)
            + (Network.Status == CaptureStatus.Captured ? 1 : 0);

    public static ContextSnapshot Missing(Guid id, DateTimeOffset at, CaptureStatus status) => new(
        id,
        at,
        LocationReading.Missing(status),
        SensorReading.AllMissing(status),
        BatteryReading.Missing(status),
        NetworkReading.Missing(status));
}
