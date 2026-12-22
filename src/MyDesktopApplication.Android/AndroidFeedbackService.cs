using System.Collections.Concurrent;
using Android.Media;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Audio;
using Application = Android.App.Application;

namespace MyDesktopApplication.Android;

public sealed class AndroidFeedbackService : IFeedbackService
{
    private const int MaxStreams = 4;

    private readonly AndroidHaptics _haptics = new();
    private readonly ConcurrentDictionary<FeedbackCue, int> _samples = new();
    private readonly ConcurrentDictionary<int, bool> _ready = new();
    private volatile SoundPool? _pool;

    public AndroidFeedbackService()
    {
        _ = Task.Run(LoadSounds);
    }

    public void Play(FeedbackCue cue, FeedbackChannels channels)
    {
        if (channels.HasFlag(FeedbackChannels.Sound))
            PlaySound(cue);
        if (channels.HasFlag(FeedbackChannels.Haptics))
            _haptics.Play(cue);
    }

    private void PlaySound(FeedbackCue cue)
    {
        if (_pool is { } pool && _samples.TryGetValue(cue, out var sample) && _ready.ContainsKey(sample))
            pool.Play(sample, 1f, 1f, 1, 0, 1f);
    }

    private void LoadSounds()
    {
        try
        {
            var attributes = new AudioAttributes.Builder()
                .SetUsage(AudioUsageKind.Game)!
                .SetContentType(AudioContentType.Sonification)!
                .Build();
            var pool = new SoundPool.Builder()
                .SetMaxStreams(MaxStreams)!
                .SetAudioAttributes(attributes)!
                .Build()!;

            pool.LoadComplete += (_, e) =>
            {
                if (e.Status == 0)
                    _ready[e.SampleId] = true;
            };

            foreach (var cue in Enum.GetValues<FeedbackCue>())
                _samples[cue] = pool.Load(GetWavPath(cue), 1);
            _pool = pool;
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or IOException or UnauthorizedAccessException)
        {
            global::Android.Util.Log.Warn("CountryQuiz", $"Sounds are unavailable: {ex.Message}");
        }
    }

    private static string GetWavPath(FeedbackCue cue)
    {
        var path = System.IO.Path.Combine(Application.Context.CacheDir!.AbsolutePath, ToneSynthesizer.GetFileName(cue));
        if (!System.IO.File.Exists(path) || new System.IO.FileInfo(path).Length <= ToneSynthesizer.HeaderLength)
            System.IO.File.WriteAllBytes(path, ToneSynthesizer.ForCue(cue));
        return path;
    }
}
