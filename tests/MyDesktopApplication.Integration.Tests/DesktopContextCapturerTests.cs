using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Infrastructure.Context;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public sealed class DesktopContextCapturerTests : IDisposable
{
    private readonly DirectoryInfo _supplies = Directory.CreateTempSubdirectory("countryquiz-power-");

    public void Dispose() => _supplies.Delete(recursive: true);

    [Fact]
    public void Battery_IsReadFromTheLinuxPowerSupplyFolder()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows reads the battery from its own API.");
        AddSupply("AC", ("type", "Mains"));
        AddSupply("mouse", ("type", "Battery"), ("scope", "Device"), ("capacity", "12"));
        AddSupply("BAT0", ("type", "Battery"), ("capacity", "87"), ("status", "Discharging"));

        var battery = new DesktopContextCapturer(_supplies.FullName).ReadBattery();

        battery.ShouldBe(new BatteryReading(CaptureStatus.Captured, 87, false));
    }

    [Fact]
    public void Battery_IsUnavailable_OnAPcWithoutOne()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows reads the battery from its own API.");

        new DesktopContextCapturer(_supplies.FullName).ReadBattery().Status.ShouldBe(CaptureStatus.Unavailable);
    }

    [Fact]
    public async Task LocationAndSensors_AreReportedAsUnavailable()
    {
        var capturer = new DesktopContextCapturer();

        capturer.ProbeLocation().ShouldBe(CaptureStatus.Unavailable);
        var sensors = await capturer.CaptureSensorsAsync(TimeSpan.Zero, TestContext.Current.CancellationToken);
        sensors.Count.ShouldBe(10);
        sensors.ShouldAllBe(sensor => sensor.Status == CaptureStatus.Unavailable);
    }

    private void AddSupply(string name, params (string File, string Value)[] values)
    {
        var folder = _supplies.CreateSubdirectory(name);
        foreach (var (file, value) in values)
            File.WriteAllText(Path.Combine(folder.FullName, file), value + "\n");
    }
}
