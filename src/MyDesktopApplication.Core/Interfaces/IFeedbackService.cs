namespace MyDesktopApplication.Core.Interfaces;

public enum FeedbackCue
{
    Tap,
    Correct,
    Incorrect,
    Like,
    Dislike,
    Match,
    Milestone,
    Success
}

[Flags]
public enum FeedbackChannels
{
    None = 0,
    Sound = 1,
    Haptics = 2
}

public interface IFeedbackService
{
    void Play(FeedbackCue cue, FeedbackChannels channels);
}
