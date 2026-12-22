using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Shared.Services;

public sealed class FeedbackPlayer
{
    private readonly AppPreferences _preferences;
    private readonly IFeedbackService? _service;

    public FeedbackPlayer(AppPreferences preferences, IFeedbackService? service = null)
    {
        _preferences = preferences;
        _service = service;
    }

    public void Play(FeedbackCue cue)
    {
        var channels = FeedbackChannels.None;
        if (_preferences.SoundEnabled)
            channels |= FeedbackChannels.Sound;
        if (_preferences.HapticsEnabled)
            channels |= FeedbackChannels.Haptics;

        if (channels != FeedbackChannels.None)
            _service?.Play(cue, channels);
    }
}
