namespace MyDesktopApplication.Core.Entities;

public class GameState : EntityBase
{
    public string UserId { get; set; } = "default";
    public int CurrentScore { get; set; }
    public int HighScore { get; set; }
    public int CurrentStreak { get; set; }
    public int BestStreak { get; set; }
    public int TotalCorrect { get; set; }
    public int TotalAnswered { get; set; }
    public int LegacyCorrect { get; set; }
    public int LegacyAnswered { get; set; }
    public QuestionType? SelectedQuestionType { get; set; }

    public double Accuracy => TotalAnswered > 0 ? (double)TotalCorrect / TotalAnswered : 0;
    public double AccuracyPercentage => Accuracy * 100;

    public void RecordAnswer(bool isCorrect)
    {
        TotalAnswered++;
        if (isCorrect)
        {
            TotalCorrect++;
            CurrentScore++;
            CurrentStreak++;
            HighScore = Math.Max(HighScore, CurrentScore);
            BestStreak = Math.Max(BestStreak, CurrentStreak);
        }
        else
        {
            CurrentStreak = 0;
        }

        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Reset()
    {
        CurrentScore = 0;
        CurrentStreak = 0;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Clear()
    {
        Reset();
        HighScore = 0;
        BestStreak = 0;
        TotalCorrect = 0;
        TotalAnswered = 0;
        LegacyCorrect = 0;
        LegacyAnswered = 0;
    }

    public GameState Clone() => (GameState)MemberwiseClone();

    public void CopyFrom(GameState other)
    {
        ArgumentNullException.ThrowIfNull(other);
        CurrentScore = other.CurrentScore;
        HighScore = other.HighScore;
        CurrentStreak = other.CurrentStreak;
        BestStreak = other.BestStreak;
        TotalCorrect = other.TotalCorrect;
        TotalAnswered = other.TotalAnswered;
        LegacyCorrect = other.LegacyCorrect;
        LegacyAnswered = other.LegacyAnswered;
        SelectedQuestionType = other.SelectedQuestionType;
        UpdatedAt = other.UpdatedAt;
    }
}
