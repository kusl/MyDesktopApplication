using System.Buffers.Binary;
using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Shared.Audio;

public static class ToneSynthesizer
{
    public const int SampleRate = 44_100;
    public const int HeaderLength = 44;

    private const int Version = 2;
    private const double FadeOutSeconds = 0.004;

    public static string GetFileName(FeedbackCue cue) => $"sfx-v{Version}-{cue.ToString().ToLowerInvariant()}.wav";

    public static byte[] ForCue(FeedbackCue cue) => CreateWav(Render(cue));

    public static short[] Render(FeedbackCue cue) => cue switch
    {
        FeedbackCue.Correct => Arpeggio([587.33, 739.99, 880.00, 1174.66], step: 0.07, ring: 0.50, peak: 0.75),
        FeedbackCue.Milestone => Arpeggio([587.33, 739.99, 880.00, 1174.66, 1479.98], step: 0.08, ring: 0.80, peak: 0.80),
        FeedbackCue.Like => Arpeggio([659.25, 987.77, 1318.51], step: 0.055, ring: 0.32, peak: 0.60),
        FeedbackCue.Match => Arpeggio([493.88, 587.33, 783.99], step: 0.09, ring: 0.55, peak: 0.65),
        FeedbackCue.Success => Arpeggio([523.25, 659.25, 783.99, 1046.50], step: 0.025, ring: 0.90, peak: 0.75),
        FeedbackCue.Incorrect => DoubleBuzz(),
        FeedbackCue.Dislike => Thud(),
        _ => Click()
    };

    public static byte[] CreateWav(ReadOnlySpan<short> samples)
    {
        var dataLength = samples.Length * sizeof(short);
        var wav = new byte[HeaderLength + dataLength];
        var span = wav.AsSpan();

        "RIFF"u8.CopyTo(span);
        BinaryPrimitives.WriteInt32LittleEndian(span[4..], HeaderLength - 8 + dataLength);
        "WAVE"u8.CopyTo(span[8..]);
        "fmt "u8.CopyTo(span[12..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(span[20..], 1);
        BinaryPrimitives.WriteInt16LittleEndian(span[22..], 1);
        BinaryPrimitives.WriteInt32LittleEndian(span[24..], SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(span[28..], SampleRate * sizeof(short));
        BinaryPrimitives.WriteInt16LittleEndian(span[32..], sizeof(short));
        BinaryPrimitives.WriteInt16LittleEndian(span[34..], 16);
        "data"u8.CopyTo(span[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(span[40..], dataLength);

        for (var i = 0; i < samples.Length; i++)
            BinaryPrimitives.WriteInt16LittleEndian(span[(HeaderLength + (i * sizeof(short)))..], samples[i]);

        return wav;
    }

    private static short[] Click() => Sample(0.04, 0.35, t =>
        ((0.6 * Sine(1_800, t)) + (0.4 * Sine(600, t))) * Math.Exp(-120 * t));

    private static short[] DoubleBuzz() => Sample(0.26, 0.45, t =>
        (Sine(155, t) + (0.4 * Sine(310, t))) * (Pulse(t, 0.09) + Pulse(t - 0.13, 0.09)));

    private static short[] Thud()
    {
        const double low = 110;
        const double drop = 130;
        const double rate = 18;
        return Sample(0.22, 0.55, t =>
        {
            var phase = (low * t) + (drop / rate * (1 - Math.Exp(-rate * t)));
            return Math.Sin(2 * Math.PI * phase) * Math.Min(1, t / 0.003) * Math.Exp(-14 * t);
        });
    }

    private static short[] Arpeggio(double[] notes, double step, double ring, double peak)
        => Sample((step * (notes.Length - 1)) + ring, peak, t =>
        {
            var value = 0.0;
            for (var i = 0; i < notes.Length; i++)
            {
                var elapsed = t - (i * step);
                if (elapsed >= 0)
                    value += Bell(notes[i], elapsed) * Math.Exp(-6 * elapsed);
            }

            return value;
        });

    private static double Bell(double frequency, double t)
        => Sine(frequency, t)
            + (0.45 * Sine(2.01 * frequency, t) * Math.Exp(-4 * t))
            + (0.20 * Sine(3.02 * frequency, t) * Math.Exp(-8 * t));

    private static double Pulse(double t, double length)
        => t < 0 || t > length ? 0 : Math.Min(1, Math.Min(t / 0.006, (length - t) / 0.02));

    private static double Sine(double frequency, double t) => Math.Sin(2 * Math.PI * frequency * t);

    private static short[] Sample(double seconds, double peak, Func<double, double> wave)
    {
        var count = (int)(SampleRate * seconds);
        var fadeOut = (int)(SampleRate * FadeOutSeconds);
        var values = new double[count];
        var loudest = 0.0;

        for (var i = 0; i < count; i++)
        {
            var remaining = count - 1 - i;
            var fade = remaining < fadeOut ? (double)remaining / fadeOut : 1;
            values[i] = wave((double)i / SampleRate) * fade;
            loudest = Math.Max(loudest, Math.Abs(values[i]));
        }

        var gain = loudest > 0 ? peak * short.MaxValue / loudest : 0;
        return Array.ConvertAll(values, value => (short)Math.Round(value * gain));
    }
}
