using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Ranking;
using MyDesktopApplication.Shared.Data;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public enum MatchChoice
{
    None,
    Left,
    Right
}

public partial class MatchViewModel : PageViewModel, ICelebrationSource
{
    private const int MatchesPerMilestone = 10;

    private static readonly TimeSpan DefaultReveal = TimeSpan.FromMilliseconds(520);
    private static readonly TimeSpan CalmReveal = TimeSpan.FromMilliseconds(260);

    private readonly IMatchVoteRepository? _repository;
    private readonly IActionRecorder? _recorder;
    private readonly IGameTelemetry? _telemetry;
    private readonly IContextSnapshotProvider? _contexts;
    private readonly FeedbackPlayer _feedback;
    private readonly TimeSpan? _reveal;
    private readonly Random _random = new();
    private readonly IReadOnlyList<Country> _countries = CountryData.GetAllCountries();
    private readonly Dictionary<string, int> _matchCounts = [];
    private Dictionary<string, double> _ratings = [];

    [ObservableProperty] private Country? _left;
    [ObservableProperty] private Country? _right;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    private int _totalMatches;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLeftChosen))]
    [NotifyPropertyChangedFor(nameof(IsRightChosen))]
    private MatchChoice _choice;

    public MatchViewModel() : this(null)
    {
    }

    public MatchViewModel(
        IMatchVoteRepository? repository,
        IActionRecorder? recorder = null,
        IGameTelemetry? telemetry = null,
        IContextSnapshotProvider? contexts = null,
        AppPreferences? preferences = null,
        FeedbackPlayer? feedback = null,
        TimeSpan? reveal = null)
    {
        _repository = repository;
        _recorder = recorder;
        _telemetry = telemetry;
        _contexts = contexts;
        _reveal = reveal;
        Preferences = preferences ?? new AppPreferences();
        _feedback = feedback ?? new FeedbackPlayer(Preferences);
        PickNext();
    }

    public event EventHandler<Celebration>? Celebrated;

    public AppPreferences Preferences { get; }
    public string CountText => TotalMatches == 1 ? "1 matchup" : $"{TotalMatches:N0} matchups";
    public bool IsLeftChosen => Choice == MatchChoice.Left;
    public bool IsRightChosen => Choice == MatchChoice.Right;

    public override Task InitializeAsync() => ReloadAsync();

    public override Task ActivateAsync()
    {
        _contexts?.Prefetch();
        return Task.CompletedTask;
    }

    public async Task ReloadAsync()
    {
        _matchCounts.Clear();
        _ratings = [];
        var total = 0;

        if (_repository is not null)
        {
            var votes = await Task.Run(() => _repository.GetForUserAsync(UserId));
            total = votes.Count;
            foreach (var vote in votes)
            {
                CountMatch(vote.WinnerCode);
                CountMatch(vote.LoserCode);
            }

            _ratings = new Dictionary<string, double>(EloRatingService.Rate(votes));
        }

        TotalMatches = total;
        PickNext();
    }

    [RelayCommand]
    private Task PickLeft() => VoteAsync(MatchChoice.Left);

    [RelayCommand]
    private Task PickRight() => VoteAsync(MatchChoice.Right);

    private async Task VoteAsync(MatchChoice choice)
    {
        if (Choice != MatchChoice.None || Left is not { } left || Right is not { } right)
            return;

        var (winner, loser) = choice == MatchChoice.Left ? (left, right) : (right, left);
        Choice = choice;
        _feedback.Play(FeedbackCue.Match);

        EloRatingService.Apply(_ratings, winner.Code, loser.Code);
        CountMatch(winner.Code);
        CountMatch(loser.Code);
        TotalMatches++;
        _telemetry?.RecordMatch();
        _recorder?.Record(new MatchVote
        {
            UserId = UserId,
            WinnerCode = winner.Code,
            LoserCode = loser.Code,
            VotedAt = DateTimeOffset.UtcNow
        });

        if (TotalMatches % MatchesPerMilestone == 0)
            Celebrated?.Invoke(this, new Celebration($"{TotalMatches:N0} matchups!", 2));

        await Task.Delay(_reveal ?? (Preferences.ReduceMotion ? CalmReveal : DefaultReveal));
        PickNext();
    }

    private void PickNext()
    {
        if (_countries.Count >= 2)
            (Left, Right) = CountrySelector.NextMatch(_countries, _matchCounts, _ratings, _random);
        Choice = MatchChoice.None;
    }

    private void CountMatch(string code) => _matchCounts[code] = _matchCounts.GetValueOrDefault(code) + 1;
}
