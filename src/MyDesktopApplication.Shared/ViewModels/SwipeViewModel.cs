using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Ranking;
using MyDesktopApplication.Shared.Data;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class SwipeViewModel : PageViewModel
{
    private readonly ISwipeVoteRepository? _repository;
    private readonly IActionRecorder? _recorder;
    private readonly IGameTelemetry? _telemetry;
    private readonly IContextSnapshotProvider? _contexts;
    private readonly FeedbackPlayer _feedback;
    private readonly Random _random = new();
    private readonly IReadOnlyList<Country> _countries = CountryData.GetAllCountries();
    private readonly Dictionary<string, DateTimeOffset> _lastSeen = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CurrentSummary))]
    private Country? _current;

    [ObservableProperty] private Country? _next;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CountText))]
    private int _totalSwipes;

    public SwipeViewModel() : this(null)
    {
    }

    public SwipeViewModel(
        ISwipeVoteRepository? repository,
        IActionRecorder? recorder = null,
        IGameTelemetry? telemetry = null,
        IContextSnapshotProvider? contexts = null,
        AppPreferences? preferences = null,
        FeedbackPlayer? feedback = null)
    {
        _repository = repository;
        _recorder = recorder;
        _telemetry = telemetry;
        _contexts = contexts;
        Preferences = preferences ?? new AppPreferences();
        _feedback = feedback ?? new FeedbackPlayer(Preferences);
        DealBoth();
    }

    public AppPreferences Preferences { get; }
    public string CountText => TotalSwipes == 1 ? "1 swipe" : $"{TotalSwipes:N0} swipes";
    public string CurrentSummary => Current?.GetSummary() ?? string.Empty;

    public override Task InitializeAsync() => ReloadAsync();

    public override Task ActivateAsync()
    {
        _contexts?.Prefetch();
        return Task.CompletedTask;
    }

    public async Task ReloadAsync()
    {
        _lastSeen.Clear();
        var total = 0;
        if (_repository is not null)
        {
            var votes = await Task.Run(() => _repository.GetForUserAsync(UserId));
            total = votes.Count;
            foreach (var vote in votes)
                _lastSeen[vote.CountryCode] = vote.VotedAt;
        }

        TotalSwipes = total;
        DealBoth();
    }

    [RelayCommand]
    private void Like() => Vote(liked: true);

    [RelayCommand]
    private void Dislike() => Vote(liked: false);

    private void Vote(bool liked)
    {
        if (Current is not { } country)
            return;

        _feedback.Play(liked ? FeedbackCue.Like : FeedbackCue.Dislike);

        var now = DateTimeOffset.UtcNow;
        _lastSeen[country.Code] = now;
        TotalSwipes++;
        _telemetry?.RecordSwipe(liked);
        _recorder?.Record(new SwipeVote
        {
            UserId = UserId,
            CountryCode = country.Code,
            Liked = liked,
            VotedAt = now
        });

        Current = Next;
        Next = Deal(Current?.Code);
    }

    private void DealBoth()
    {
        Current = Deal(null);
        Next = Deal(Current?.Code);
    }

    private Country? Deal(string? exclude)
        => _countries.Count == 0 ? null : CountrySelector.NextSwipe(_countries, _lastSeen, _random, exclude);
}
