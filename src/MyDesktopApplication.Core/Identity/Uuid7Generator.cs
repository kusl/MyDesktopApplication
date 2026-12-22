using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Core.Identity;

public sealed class Uuid7Generator : IMonotonicIdGenerator
{
    private const int MaxRandA = 0xFFF;
    private const int InitialRandALimit = 0x800;

    private readonly Lock _gate = new();
    private readonly TimeProvider _clock;
    private readonly Random _random;
    private long _lastMilliseconds = -1;
    private int _lastRandA;

    public Uuid7Generator(TimeProvider clock, Random? random = null)
    {
        ArgumentNullException.ThrowIfNull(clock);
        _clock = clock;
        _random = random ?? Random.Shared;
    }

    public static Uuid7Generator Shared { get; } = new(TimeProvider.System);

    public Guid Next() => Next(_clock.GetUtcNow());

    public Guid Next(DateTimeOffset timestamp)
    {
        lock (_gate)
        {
            var milliseconds = Math.Max(0, timestamp.ToUnixTimeMilliseconds());
            var randA = _random.Next(InitialRandALimit);

            if (milliseconds <= _lastMilliseconds)
            {
                milliseconds = _lastMilliseconds;
                randA = _lastRandA + 1;
                if (randA > MaxRandA)
                {
                    milliseconds++;
                    randA = _random.Next(InitialRandALimit);
                }
            }

            _lastMilliseconds = milliseconds;
            _lastRandA = randA;
            return Compose(milliseconds, randA);
        }
    }

    private static Guid Compose(long milliseconds, int randA)
    {
        Span<byte> bytes = stackalloc byte[16];
        Guid.CreateVersion7(DateTimeOffset.FromUnixTimeMilliseconds(milliseconds))
            .TryWriteBytes(bytes, bigEndian: true, out _);
        bytes[6] = (byte)(0x70 | (randA >> 8));
        bytes[7] = (byte)(randA & 0xFF);
        return new Guid(bytes, bigEndian: true);
    }
}
