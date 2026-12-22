using System.Text.Json.Serialization;

namespace MyDesktopApplication.Core.Context;

public sealed record LocationReading
{
    [JsonConstructor]
    public LocationReading(
        CaptureStatus status,
        double? latitude = null,
        double? longitude = null,
        double? accuracyM = null,
        double? altitudeM = null,
        double? speedMps = null,
        double? bearingDeg = null,
        DateTimeOffset? fixTime = null,
        string? provider = null)
    {
        ReadingGuard.RequireFinite(latitude, longitude, accuracyM, altitudeM, speedMps, bearingDeg);

        if (status == CaptureStatus.Captured)
        {
            if (latitude is not (>= -90 and <= 90))
                throw new ArgumentException("A captured location needs a latitude from -90 to 90.", nameof(latitude));
            if (longitude is not (>= -180 and <= 180))
                throw new ArgumentException("A captured location needs a longitude from -180 to 180.", nameof(longitude));
        }
        else
        {
            ReadingGuard.RequireEmpty(latitude, longitude, accuracyM, altitudeM, speedMps, bearingDeg, fixTime, provider);
        }

        Status = status;
        Latitude = latitude;
        Longitude = longitude;
        AccuracyM = accuracyM;
        AltitudeM = altitudeM;
        SpeedMps = speedMps;
        BearingDeg = bearingDeg;
        FixTime = fixTime;
        Provider = provider;
    }

    public CaptureStatus Status { get; }
    public double? Latitude { get; }
    public double? Longitude { get; }
    public double? AccuracyM { get; }
    public double? AltitudeM { get; }
    public double? SpeedMps { get; }
    public double? BearingDeg { get; }
    public DateTimeOffset? FixTime { get; }
    public string? Provider { get; }

    public static LocationReading Missing(CaptureStatus status) => new(status);
}
