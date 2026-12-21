using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Ranking;
using MyDesktopApplication.Shared.Data;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class RanksViewModel : PageViewModel
{
    private const string UserId = "default";

    private readonly ISwipeVoteRepository? _swipeRepository;
    private readonly IMatchVoteRepository? _matchRepository;
    private readonly IReadOnlyDictionary<string, Country> _countriesByCode;

    [ObservableProperty] private bool _showSwipe = true;

    public bool ShowMatch => !ShowSwipe;

    public ObservableCollection<LeaderboardRowViewModel> SwipeRows { get; } = new();
    public ObservableCollection<LeaderboardRowViewModel> MatchRows { get; } = new();

    public bool SwipeEmpty => SwipeRows.Count == 0;
    public bool MatchEmpty => MatchRows.Count == 0;

    public RanksViewModel() : this(null, null) { }

    public RanksViewModel(ISwipeVoteRepository? swipeRepository, IMatchVoteRepository? matchRepository)
    {
        _swipeRepository = swipeRepository;
        _matchRepository = matchRepository;
        _countriesByCode = CountryData.GetAllCountries().ToDictionary(c => c.Code);
    }

    public override Task InitializeAsync() => ActivateAsync();

    public override Task ActivateAsync() => RefreshAsync();

    [RelayCommand]
    private void ShowSwipeTab() => ShowSwipe = true;

    [RelayCommand]
    private void ShowMatchTab() => ShowSwipe = false;

    public async Task RefreshAsync()
    {
        SwipeRows.Clear();
        MatchRows.Clear();

        if (_swipeRepository is not null)
        {
            var votes = await _swipeRepository.GetForUserAsync(UserId);
            var ranked = SwipeRankingService.Rank(votes, DateTime.UtcNow);
            var rank = 1;
            foreach (var entry in ranked)
            {
                if (!_countriesByCode.TryGetValue(entry.CountryCode, out var country))
                    continue;
                var text = $"{entry.Score:+0.0;-0.0;0.0}   \U0001F44D{entry.Likes}  \U0001F44E{entry.Dislikes}";
                SwipeRows.Add(new LeaderboardRowViewModel(rank++, country, entry.Score, text));
            }
        }

        if (_matchRepository is not null)
        {
            var votes = await _matchRepository.GetForUserAsync(UserId);
            var ratings = EloRatingService.Rate(votes);
            var counts = new Dictionary<string, int>();
            foreach (var vote in votes)
            {
                counts[vote.WinnerCode] = counts.GetValueOrDefault(vote.WinnerCode) + 1;
                counts[vote.LoserCode] = counts.GetValueOrDefault(vote.LoserCode) + 1;
            }
            var rank = 1;
            foreach (var pair in ratings.OrderByDescending(p => p.Value))
            {
                if (!_countriesByCode.TryGetValue(pair.Key, out var country))
                    continue;
                var played = counts.GetValueOrDefault(pair.Key);
                var text = $"{pair.Value:0} Elo   {played} played";
                MatchRows.Add(new LeaderboardRowViewModel(rank++, country, pair.Value, text));
            }
        }

        OnPropertyChanged(nameof(SwipeEmpty));
        OnPropertyChanged(nameof(MatchEmpty));
    }

    partial void OnShowSwipeChanged(bool value) => OnPropertyChanged(nameof(ShowMatch));
}
