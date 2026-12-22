using System.Globalization;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Infrastructure.Context;

public sealed class DesktopContextCapturer : IContextCapturer
{
    private const string LinuxPowerSupplyRoot = "/sys/class/power_supply";
    private const string LinuxNetworkRoot = "/sys/class/net";

    private readonly string _powerSupplyRoot;

    public DesktopContextCapturer() : this(LinuxPowerSupplyRoot)
    {
    }

    public DesktopContextCapturer(string powerSupplyRoot) => _powerSupplyRoot = powerSupplyRoot;

    public ContextReadiness Probe() => new(
        CaptureStatus.Unavailable,
        CaptureStatus.Unavailable,
        0,
        ReadBattery(),
        ReadNetwork());

    public CaptureStatus ProbeLocation() => CaptureStatus.Unavailable;

    public Task<LocationReading> CaptureLocationAsync(TimeSpan timeout, CancellationToken ct = default)
        => Task.FromResult(LocationReading.Missing(CaptureStatus.Unavailable));

    public Task<IReadOnlyList<SensorReading>> CaptureSensorsAsync(TimeSpan timeout, CancellationToken ct = default)
        => Task.FromResult(SensorReading.AllMissing(CaptureStatus.Unavailable));

    public BatteryReading ReadBattery()
    {
        try
        {
            if (OperatingSystem.IsWindows())
                return ReadWindowsBattery();
            return Directory.Exists(_powerSupplyRoot)
                ? ReadLinuxBattery(_powerSupplyRoot)
                : BatteryReading.Missing(CaptureStatus.Unavailable);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException)
        {
            return BatteryReading.Missing(CaptureStatus.Error);
        }
    }

    public NetworkReading ReadNetwork()
    {
        try
        {
            if (!NetworkInterface.GetIsNetworkAvailable())
                return NetworkReading.Captured(NetworkKind.Offline);

            var active = NetworkInterface.GetAllNetworkInterfaces()
                .Where(IsCandidate)
                .OrderByDescending(HasGateway)
                .FirstOrDefault();
            return NetworkReading.Captured(active is null ? NetworkKind.Other : GetKind(active));
        }
        catch (NetworkInformationException)
        {
            return NetworkReading.Missing(CaptureStatus.Error);
        }
    }

    private static BatteryReading ReadLinuxBattery(string root)
    {
        foreach (var supply in Directory.EnumerateDirectories(root))
        {
            if (ReadValue(supply, "type") != "Battery" || ReadValue(supply, "scope") == "Device")
                continue;
            if (!int.TryParse(ReadValue(supply, "capacity"), CultureInfo.InvariantCulture, out var percent))
                continue;
            var isCharging = ReadValue(supply, "status") is "Charging" or "Full";
            return new BatteryReading(CaptureStatus.Captured, Math.Clamp(percent, 0, 100), isCharging);
        }

        return BatteryReading.Missing(CaptureStatus.Unavailable);
    }

    private static string? ReadValue(string supply, string name)
    {
        var path = Path.Combine(supply, name);
        return File.Exists(path) ? File.ReadAllText(path).Trim() : null;
    }

    private static BatteryReading ReadWindowsBattery()
    {
        const byte NoBatteryFlag = 128;
        const byte UnknownPercent = 255;

        if (!GetSystemPowerStatus(out var status)
            || (status.BatteryFlag & NoBatteryFlag) != 0
            || status.BatteryLifePercent == UnknownPercent)
        {
            return BatteryReading.Missing(CaptureStatus.Unavailable);
        }

        return new BatteryReading(
            CaptureStatus.Captured,
            Math.Clamp((int)status.BatteryLifePercent, 0, 100),
            status.ACLineStatus == 1);
    }

    private static bool IsCandidate(NetworkInterface adapter)
        => adapter.OperationalStatus == OperationalStatus.Up
            && adapter.NetworkInterfaceType is not (NetworkInterfaceType.Loopback or NetworkInterfaceType.Tunnel);

    private static bool HasGateway(NetworkInterface adapter)
        => adapter.GetIPProperties().GatewayAddresses.Count > 0;

    private static NetworkKind GetKind(NetworkInterface adapter)
    {
        if (Directory.Exists(Path.Combine(LinuxNetworkRoot, adapter.Name, "wireless")))
            return NetworkKind.Wifi;

        return adapter.NetworkInterfaceType switch
        {
            NetworkInterfaceType.Wireless80211 => NetworkKind.Wifi,
            NetworkInterfaceType.Wwanpp or NetworkInterfaceType.Wwanpp2 => NetworkKind.Cellular,
            NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet
                or NetworkInterfaceType.FastEthernetT or NetworkInterfaceType.FastEthernetFx => NetworkKind.Ethernet,
            _ => NetworkKind.Other
        };
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus;
        public byte BatteryFlag;
        public byte BatteryLifePercent;
        public byte SystemStatusFlag;
        public uint BatteryLifeTime;
        public uint BatteryFullLifeTime;
    }
}
