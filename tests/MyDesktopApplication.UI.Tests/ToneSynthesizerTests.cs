using System.Buffers.Binary;
using System.Text;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Audio;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class ToneSynthesizerTests
{
    public static TheoryData<FeedbackCue> Cues => new(Enum.GetValues<FeedbackCue>());

    [Theory]
    [MemberData(nameof(Cues))]
    public void Wav_HasAConsistentHeader(FeedbackCue cue)
    {
        var wav = ToneSynthesizer.ForCue(cue);

        Encoding.ASCII.GetString(wav, 0, 4).ShouldBe("RIFF");
        Encoding.ASCII.GetString(wav, 8, 4).ShouldBe("WAVE");
        BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(4)).ShouldBe(wav.Length - 8);
        BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(24)).ShouldBe(ToneSynthesizer.SampleRate);
        BinaryPrimitives.ReadInt32LittleEndian(wav.AsSpan(40)).ShouldBe(wav.Length - ToneSynthesizer.HeaderLength);
    }

    [Theory]
    [MemberData(nameof(Cues))]
    public void Sound_IsAudibleShortAndEndsInSilence(FeedbackCue cue)
    {
        var samples = ToneSynthesizer.Render(cue);
        var peak = samples.Max(sample => Math.Abs((int)sample));

        peak.ShouldBeInRange(short.MaxValue / 4, (int)(short.MaxValue * 0.85));
        (samples.Length / (double)ToneSynthesizer.SampleRate).ShouldBeInRange(0.02, 1.5);
        samples[^1].ShouldBe((short)0);
    }

    [Theory]
    [MemberData(nameof(Cues))]
    public void Sound_IsTheSameEveryTime(FeedbackCue cue)
    {
        ToneSynthesizer.ForCue(cue).SequenceEqual(ToneSynthesizer.ForCue(cue)).ShouldBeTrue();
    }

    [Fact]
    public void FileNames_AreVersionedAndUnique()
    {
        var names = Enum.GetValues<FeedbackCue>().Select(ToneSynthesizer.GetFileName).ToList();

        names.Distinct().Count().ShouldBe(names.Count);
        names.ShouldAllBe(name => name.StartsWith("sfx-v2-") && name.EndsWith(".wav"));
    }
}
