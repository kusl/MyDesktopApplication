namespace MyDesktopApplication.Core.Interfaces;

public enum FeedbackCue
{
    Tap,
    Correct,
    Incorrect,
    Like,
    Dislike
}

public interface IFeedbackService
{
    void Play(FeedbackCue cue);
}
