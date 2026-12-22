using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Progress;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class GameStateReconcilerTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    [Fact]
    public void Totals_ComeFromTheAnswers()
    {
        var state = new GameState { TotalAnswered = 99, TotalCorrect = 98 };

        GameStateReconciler.Reconcile(state, null, Answers(true, true, false, true));

        state.TotalAnswered.ShouldBe(4);
        state.TotalCorrect.ShouldBe(3);
        state.BestStreak.ShouldBe(2);
    }

    [Fact]
    public void AnswersFromBeforeEventsWereStored_StillCount()
    {
        var state = new GameState { LegacyAnswered = 10, LegacyCorrect = 7 };

        GameStateReconciler.Reconcile(state, null, Answers(true, false));

        state.TotalAnswered.ShouldBe(12);
        state.TotalCorrect.ShouldBe(8);
    }

    [Fact]
    public void Merge_KeepsTheBestOfBoth()
    {
        var local = new GameState { TotalAnswered = 3, CurrentScore = 2, HighScore = 5, BestStreak = 9 };
        var imported = new GameState { TotalAnswered = 8, CurrentScore = 7, HighScore = 8, BestStreak = 4 };

        GameStateReconciler.Reconcile(local, imported, Answers(true, true, false));

        local.HighScore.ShouldBe(8);
        local.BestStreak.ShouldBe(9);
        local.CurrentScore.ShouldBe(2);
    }

    [Fact]
    public void Merge_Twice_ChangesNothingMore()
    {
        var local = new GameState();
        var imported = new GameState { TotalAnswered = 8, TotalCorrect = 6, LegacyAnswered = 8, LegacyCorrect = 6, HighScore = 6 };

        GameStateReconciler.Reconcile(local, imported, []);
        GameStateReconciler.Reconcile(local, imported, []);

        local.TotalAnswered.ShouldBe(8);
        local.TotalCorrect.ShouldBe(6);
        local.HighScore.ShouldBe(6);
    }

    private static IEnumerable<QuizAnswer> Answers(params bool[] results)
        => results.Select((isCorrect, index) => new QuizAnswer { IsCorrect = isCorrect, AnsweredAt = Now.AddSeconds(index) });
}
