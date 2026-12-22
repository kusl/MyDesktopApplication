using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Progress;

public static class GameStateReconciler
{
    public static void Reconcile(GameState local, GameState? imported, IEnumerable<QuizAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(local);
        ArgumentNullException.ThrowIfNull(answers);

        if (imported is not null)
            Merge(local, imported);

        var answered = 0;
        var correct = 0;
        var streak = 0;
        var bestStreak = 0;
        foreach (var answer in answers.OrderBy(a => a.AnsweredAt).ThenBy(a => a.Id))
        {
            answered++;
            if (answer.IsCorrect)
            {
                correct++;
                streak++;
                bestStreak = Math.Max(bestStreak, streak);
            }
            else
            {
                streak = 0;
            }
        }

        local.TotalAnswered = local.LegacyAnswered + answered;
        local.TotalCorrect = local.LegacyCorrect + correct;
        local.BestStreak = Math.Max(local.BestStreak, bestStreak);
        local.HighScore = Math.Max(local.HighScore, local.CurrentScore);
        local.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void Merge(GameState local, GameState imported)
    {
        if (local.TotalAnswered == 0)
        {
            local.CurrentScore = imported.CurrentScore;
            local.CurrentStreak = imported.CurrentStreak;
            local.SelectedQuestionType ??= imported.SelectedQuestionType;
        }

        if (imported.LegacyAnswered > local.LegacyAnswered)
        {
            local.LegacyAnswered = imported.LegacyAnswered;
            local.LegacyCorrect = imported.LegacyCorrect;
        }

        local.HighScore = Math.Max(local.HighScore, imported.HighScore);
        local.BestStreak = Math.Max(local.BestStreak, imported.BestStreak);
    }
}
