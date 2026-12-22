using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Interfaces;

public interface IActionRecorder
{
    event EventHandler? SaveFailed;

    void Record(SwipeVote vote);
    void Record(MatchVote vote);
    void Record(QuizAnswer answer, GameState progress);
    void Save(GameState progress);
    Task FlushAsync();
}
