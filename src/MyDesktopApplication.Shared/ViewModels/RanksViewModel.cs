using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Ranking;
using MyDesktopApplication.Shared.Data;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class RanksViewModel : PageViewModel
{
    private const double SmallestShare = 0.06;

    private readonly ISwipeVoteRepository? _swipeRepository;
    private readonly IMatchVoteRepository? _matchRepository;
    private readonly IActionRecorder? _recorder;
    private readonly IReadOnlyDictionary<string, Country> _countriesByCode;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowMatch))]
    private bool _showSwipe = true;

    public RanksViewModel() : this(null, null)
    {
    }

    public RanksViewModel(
        ISwipeVoteRepository? swipeRepository,
        IMatchVoteRepository? matchRepository,
        IActionRecorder? recorder = null,
        AppPreferences? preferences = null)
    {
        _swipeRepository = swipeRepository;
        _matchRepository = matchRepository;
        _recorder = recorder;
        Preferences = preferences ?? new AppPreferences();
        _countriesByCode = CountryData.GetAllCountries().ToDictionary(c => c.Code);
    }

    public AppPreferences Preferences { get; }
    public bool ShowMatch => !ShowSwipe;
    public ObservableCollection<LeaderboardRowViewModel> SwipeRows { get; } = [];
    public ObservableCollection<LeaderboardRowViewModel> MatchRows { get; } = [];
    public bool SwipeEmpty => SwipeRows.Count == 0;
    public bool MatchEmpty => MatchRows.Count == 0;

    public override Task InitializeAsync() => ActivateAsync();

    public override async Task ActivateAsync()
    {
        if (_recorder is not null)
            await _recorder.FlushAsync();
        await RefreshAsync();
    }

    [RelayCommand]
    private void ShowSwipeTab() => ShowSwipe = true;

    [RelayCommand]
    private void ShowMatchTab() => ShowSwipe = false;

    public async Task RefreshAsync()
    {
        var swipes = _swipeRepository is null ? [] : await Task.Run(() => _swipeRepository.GetForUserAsync(UserId));
        var matches = _matchRepository is null ? [] : await Task.Run(() => _matchRepository.GetForUserAsync(UserId));

        Replace(SwipeRows, BuildSwipeRows(swipes));
        Replace(MatchRows, BuildMatchRows(matches));
        OnPropertyChanged(nameof(SwipeEmpty));
        OnPropertyChanged(nameof(MatchEmpty));
    }

    private List<LeaderboardRowViewModel> BuildSwipeRows(IReadOnlyList<SwipeVote> votes)
    {
        var ranked = SwipeRankingService.Rank(votes, DateTimeOffset.UtcNow)
            .Where(entry => _countriesByCode.ContainsKey(entry.CountryCode))
            .ToList();
        var toShare = CreateScale(ranked.Select(entry => entry.Score));

        return [.. ranked.Select((entry, index) => new LeaderboardRowViewModel(
            index + 1,
            _countriesByCode[entry.CountryCode],
            entry.Score,
            toShare(entry.Score),
            $"{entry.Score:+0.0;-0.0;0.0}",
            $"{Count(entry.Likes, "like")} · {Count(entry.Dislikes, "dislike")}"))];
    }

    private List<LeaderboardRowViewModel> BuildMatchRows(IReadOnlyList<MatchVote> votes)
    {
        Dictionary<string, int> played = [];
        Dictionary<string, int> won = [];
        foreach (var vote in votes)
        {
            won[vote.WinnerCode] = won.GetValueOrDefault(vote.WinnerCode) + 1;
            played[vote.WinnerCode] = played.GetValueOrDefault(vote.WinnerCode) + 1;
            played[vote.LoserCode] = played.GetValueOrDefault(vote.LoserCode) + 1;
        }

        var ranked = EloRatingService.Rate(votes)
            .Where(entry => _countriesByCode.ContainsKey(entry.Key))
            .OrderByDescending(entry => entry.Value)
            .ThenBy(entry => entry.Key, StringComparer.Ordinal)
            .ToList();
        var toShare = CreateScale(ranked.Select(entry => entry.Value));

        return [.. ranked.Select((entry, index) => new LeaderboardRowViewModel(
            index + 1,
            _countriesByCode[entry.Key],
            entry.Value,
            toShare(entry.Value),
            $"{entry.Value:0}",
            $"won {won.GetValueOrDefault(entry.Key)} of {played.GetValueOrDefault(entry.Key)}"))];
    }

    private static Func<double, double> CreateScale(IEnumerable<double> scores)
    {
        var values = scores.ToList();
        if (values.Count == 0)
            return _ => 0;

        var lowest = values.Min();
        var range = values.Max() - lowest;
        return range <= 0
            ? _ => 1
            : score => SmallestShare + ((1 - SmallestShare) * (score - lowest) / range);
    }

    private static string Count(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";

    private static void Replace(
        ObservableCollection<LeaderboardRowViewModel> target,
        IEnumerable<LeaderboardRowViewModel> rows)
    {
        target.Clear();
        foreach (var row in rows)
            target.Add(row);
    }
}
