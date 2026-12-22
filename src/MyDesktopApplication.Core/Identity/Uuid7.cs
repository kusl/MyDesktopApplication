using System.Security.Cryptography;
using System.Text;

namespace MyDesktopApplication.Core.Identity;

public static class Uuid7
{
    public static bool IsValid(Guid id) => id.Version == 7 && (id.Variant & 0b1100) == 0b1000;

    public static DateTimeOffset GetTimestamp(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, bigEndian: true, out _);

        var milliseconds = 0L;
        foreach (var value in bytes[..6])
            milliseconds = (milliseconds << 8) | value;

        return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
    }

    public static int GetRandA(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, bigEndian: true, out _);
        return ((bytes[6] & 0x0F) << 8) | bytes[7];
    }

    public static Guid FromContent(DateTimeOffset timestamp, string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        Span<byte> bytes = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(Encoding.UTF8.GetBytes(content), bytes);

        var milliseconds = Math.Max(0, timestamp.ToUnixTimeMilliseconds());
        for (var i = 0; i < 6; i++)
            bytes[i] = (byte)((milliseconds >> (40 - (8 * i))) & 0xFF);

        bytes[6] = (byte)(0x70 | (bytes[6] & 0x0F));
        bytes[8] = (byte)(0x80 | (bytes[8] & 0x3F));
        return new Guid(bytes[..16], bigEndian: true);
    }
}
