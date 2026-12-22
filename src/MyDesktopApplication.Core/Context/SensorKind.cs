namespace MyDesktopApplication.Core.Context;

public enum SensorKind
{
    Accelerometer = 1,
    Gyroscope = 2,
    Magnetometer = 3,
    Light = 4,
    RotationVector = 5,
    Orientation = 6,
    Pressure = 7,
    StepCounter = 8,
    AmbientTemperature = 9,
    RelativeHumidity = 10
}

public static class SensorKindExtensions
{
    public static int GetAxisCount(this SensorKind kind) => kind switch
    {
        SensorKind.Accelerometer or SensorKind.Gyroscope or SensorKind.Magnetometer or SensorKind.Orientation => 3,
        SensorKind.RotationVector => 4,
        _ => 1
    };

    public static string GetUnit(this SensorKind kind) => kind switch
    {
        SensorKind.Accelerometer => "m/s²",
        SensorKind.Gyroscope => "rad/s",
        SensorKind.Magnetometer => "µT",
        SensorKind.Light => "lx",
        SensorKind.Orientation => "°",
        SensorKind.Pressure => "hPa",
        SensorKind.StepCounter => "steps",
        SensorKind.AmbientTemperature => "°C",
        SensorKind.RelativeHumidity => "%",
        _ => string.Empty
    };
}
