using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Shared.ViewModels;

public sealed class LeaderboardRowViewModel
{
    public LeaderboardRowViewModel(int rank, Country country, double score, string scoreText)
    {
        Rank = rank;
        Country = country;
        Score = score;
        ScoreText = scoreText;
    }

    public int Rank { get; }
    public Country Country { get; }
    public double Score { get; }
    public string ScoreText { get; }

    public string RankText => $"#{Rank}";
    public string Flag => Country.Flag;
    public string Name => Country.Name;
    public string Stats => Country.GetSummary();
}
