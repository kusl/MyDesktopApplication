using System.Text.Json.Serialization;

namespace MyDesktopApplication.Core.Context;

public sealed record SensorReading
{
    [JsonConstructor]
    public SensorReading(int code, CaptureStatus status, IReadOnlyList<double>? values = null, int? accuracy = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(code);
        values ??= [];

        if (status == CaptureStatus.Captured)
        {
            if (values.Count == 0 || !values.All(double.IsFinite))
                throw new ArgumentException("A captured sensor needs finite values.", nameof(values));
        }
        else if (values.Count > 0 || accuracy is not null)
        {
            throw new ArgumentException("Only a captured sensor has values.", nameof(values));
        }

        Code = code;
        Status = status;
        Values = values;
        Accuracy = accuracy;
    }

    public int Code { get; }

    public SensorKind? Kind => Enum.IsDefined((SensorKind)Code) ? (SensorKind)Code : null;

    public CaptureStatus Status { get; }
    public IReadOnlyList<double> Values { get; }
    public int? Accuracy { get; }

    public static SensorReading Missing(SensorKind kind, CaptureStatus status) => new((int)kind, status);

    public static SensorReading Captured(SensorKind kind, IReadOnlyList<double> values, int? accuracy = null)
        => new((int)kind, CaptureStatus.Captured, values, accuracy);

    public static IReadOnlyList<SensorReading> AllMissing(CaptureStatus status)
        => [.. Enum.GetValues<SensorKind>().Select(kind => Missing(kind, status))];
}
