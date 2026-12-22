using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Shared.ViewModels;

public sealed partial class LeaderboardRowViewModel : ObservableObject
{
    private IReadOnlyList<CountryFact>? _facts;

    [ObservableProperty] private bool _isExpanded;

    public LeaderboardRowViewModel(int rank, Country country, double score, double share, string scoreText, string detail)
    {
        Rank = rank;
        Country = country;
        Score = score;
        Share = share;
        ScoreText = scoreText;
        Detail = detail;
    }

    public int Rank { get; }
    public Country Country { get; }
    public double Score { get; }
    public double Share { get; }
    public string ScoreText { get; }
    public string Detail { get; }

    public string RankText => Rank.ToString();
    public bool IsGold => Rank == 1;
    public bool IsSilver => Rank == 2;
    public bool IsBronze => Rank == 3;
    public string Flag => Country.Flag;
    public string Name => Country.Name;
    public string Continent => Country.Continent;
    public IReadOnlyList<CountryFact> Facts => _facts ??= CountryFact.For(Country);

    [RelayCommand]
    private void Toggle() => IsExpanded = !IsExpanded;
}
