using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Ranking;
using MyDesktopApplication.Shared.Data;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class MatchViewModel : PageViewModel
{
    private const string UserId = "default";

    private readonly IMatchVoteRepository? _repository;
    private readonly IGameTelemetry? _telemetry;
    private readonly IFeedbackService? _feedback;
    private readonly FeedbackSettings _feedbackSettings;
    private readonly Random _random = new();
    private readonly IReadOnlyList<Country> _countries;
    private readonly Dictionary<string, int> _matchCounts = new();
    private Dictionary<string, double> _ratings = new();

    [ObservableProperty] private Country? _left;
    [ObservableProperty] private Country? _right;
    [ObservableProperty] private int _totalMatches;

    public string CountText => TotalMatches == 1 ? "1 matchup" : $"{TotalMatches} matchups";

    public MatchViewModel() : this(null) { }

    public MatchViewModel(
        IMatchVoteRepository? repository,
        IGameTelemetry? telemetry = null,
        IFeedbackService? feedback = null,
        FeedbackSettings? feedbackSettings = null)
    {
        _repository = repository;
        _telemetry = telemetry;
        _feedback = feedback;
        _feedbackSettings = feedbackSettings ?? new FeedbackSettings();
        _countries = [.. CountryData.GetAllCountries()];
        PickNext();
    }

    public override Task InitializeAsync() => ReloadAsync();

    public async Task ReloadAsync()
    {
        _matchCounts.Clear();
        _ratings = new Dictionary<string, double>();
        TotalMatches = 0;

        if (_repository is not null)
        {
            var votes = await _repository.GetForUserAsync(UserId);
            TotalMatches = votes.Count;
            foreach (var vote in votes)
            {
                _matchCounts[vote.WinnerCode] = _matchCounts.GetValueOrDefault(vote.WinnerCode) + 1;
                _matchCounts[vote.LoserCode] = _matchCounts.GetValueOrDefault(vote.LoserCode) + 1;
            }
            _ratings = new Dictionary<string, double>(EloRatingService.Rate(votes));
        }

        PickNext();
    }

    [RelayCommand]
    private Task PickLeft() => VoteAsync(leftWon: true);

    [RelayCommand]
    private Task PickRight() => VoteAsync(leftWon: false);

    private async Task VoteAsync(bool leftWon)
    {
        var winner = leftWon ? Left : Right;
        var loser = leftWon ? Right : Left;
        if (winner is null || loser is null)
            return;

        Play(FeedbackCue.Like);

        var now = DateTime.UtcNow;
        EloRatingService.Apply(_ratings, winner.Code, loser.Code);
        _matchCounts[winner.Code] = _matchCounts.GetValueOrDefault(winner.Code) + 1;
        _matchCounts[loser.Code] = _matchCounts.GetValueOrDefault(loser.Code) + 1;
        TotalMatches++;
        _telemetry?.RecordMatch();

        if (_repository is not null)
        {
            try
            {
                await _repository.AddVoteAsync(new MatchVote
                {
                    UserId = UserId,
                    WinnerCode = winner.Code,
                    LoserCode = loser.Code,
                    VotedAt = now
                });
            }
            catch
            {
            }
        }

        PickNext();
    }

    private void PickNext()
    {
        if (_countries.Count < 2)
        {
            Left = null;
            Right = null;
            return;
        }
        var (left, right) = CountrySelector.NextMatch(_countries, _matchCounts, _ratings, _random);
        Left = left;
        Right = right;
    }

    partial void OnTotalMatchesChanged(int value) => OnPropertyChanged(nameof(CountText));

    private void Play(FeedbackCue cue)
    {
        if (_feedbackSettings.Enabled)
            _feedback?.Play(cue);
    }
}
