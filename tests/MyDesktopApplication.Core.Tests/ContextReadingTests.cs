using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Identity;
using MyDesktopApplication.Core.Serialization;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class ContextReadingTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    [Fact]
    public void Location_RejectsValuesWithoutACapture()
    {
        Should.Throw<ArgumentException>(() => new LocationReading(CaptureStatus.Timeout, 10, 20));
    }

    [Theory]
    [InlineData(91.0, 0.0)]
    [InlineData(0.0, 181.0)]
    [InlineData(double.NaN, 0.0)]
    [InlineData(0.0, double.PositiveInfinity)]
    public void Location_RejectsImpossibleCoordinates(double latitude, double longitude)
    {
        Should.Throw<ArgumentException>(() => new LocationReading(CaptureStatus.Captured, latitude, longitude));
    }

    [Fact]
    public void Location_RejectsACaptureWithoutCoordinates()
    {
        Should.Throw<ArgumentException>(() => new LocationReading(CaptureStatus.Captured));
    }

    [Fact]
    public void Sensor_RejectsNonFiniteAndMissingValues()
    {
        Should.Throw<ArgumentException>(() => SensorReading.Captured(SensorKind.Light, [double.NaN]));
        Should.Throw<ArgumentException>(() => SensorReading.Captured(SensorKind.Light, []));
        Should.Throw<ArgumentException>(() => new SensorReading(4, CaptureStatus.Unavailable, [1.0]));
    }

    [Fact]
    public void Sensor_HasTenKindsNumberedFromOne()
    {
        Enum.GetValues<SensorKind>().Select(kind => (int)kind).ShouldBe(Enumerable.Range(1, 10));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Battery_RejectsImpossibleLevels(int percent)
    {
        Should.Throw<ArgumentException>(() => new BatteryReading(CaptureStatus.Captured, percent));
    }

    [Fact]
    public void Network_NeedsAKindExactlyWhenCaptured()
    {
        Should.Throw<ArgumentException>(() => new NetworkReading(CaptureStatus.Captured));
        Should.Throw<ArgumentException>(() => new NetworkReading(CaptureStatus.Error, NetworkKind.Wifi));
    }

    [Fact]
    public void Snapshot_SurvivesAJsonRoundTrip()
    {
        var snapshot = CreateSnapshot();

        var json = HistoryJson.SerializeContext(snapshot);
        var restored = HistoryJson.DeserializeContext(json);

        HistoryJson.SerializeContext(restored).ShouldBe(json);
        restored.Id.ShouldBe(snapshot.Id);
        restored.CapturedAt.ShouldBe(Now);
        restored.Location.ShouldBe(snapshot.Location);
        restored.Sensors[0].Values.ShouldBe(snapshot.Sensors[0].Values);
        restored.CapturedCount.ShouldBe(4);
    }

    [Fact]
    public void Snapshot_WritesReadableStatusesAndNoEmptyValues()
    {
        var json = HistoryJson.SerializeContext(CreateSnapshot());

        json.ShouldContain("\"capturedAt\":\"2026-03-04T05:06:07.0000000Z\"");
        json.ShouldContain("\"Unavailable\"");
        json.ShouldNotContain("null");
        json.ShouldNotContain("NaN");
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("{\"id\":\"nope\"}")]
    public void UnreadableStoredContext_BecomesAnErrorInsteadOfAnException(string json)
    {
        HistoryJson.DeserializeContext(json).Location.Status.ShouldBe(CaptureStatus.Error);
    }

    private static ContextSnapshot CreateSnapshot() => new(
        Uuid7.FromContent(Now, "snapshot"),
        Now,
        new LocationReading(CaptureStatus.Captured, 40.7128, -74.006, 12.5, fixTime: Now, provider: "gps"),
        [
            SensorReading.Captured(SensorKind.Accelerometer, [0.1, 9.8, 0.3], 3),
            SensorReading.Missing(SensorKind.Pressure, CaptureStatus.Unavailable)
        ],
        new BatteryReading(CaptureStatus.Captured, 81, true),
        NetworkReading.Captured(NetworkKind.Wifi));
}
