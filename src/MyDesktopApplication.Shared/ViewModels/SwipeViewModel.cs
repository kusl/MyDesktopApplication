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
    private const string UserId = "default";

    private readonly ISwipeVoteRepository? _repository;
    private readonly IGameTelemetry? _telemetry;
    private readonly IFeedbackService? _feedback;
    private readonly FeedbackSettings _feedbackSettings;
    private readonly Random _random = new();
    private readonly IReadOnlyList<Country> _countries;
    private readonly Dictionary<string, DateTime> _lastSeen = new();

    [ObservableProperty] private Country? _current;
    [ObservableProperty] private int _totalSwipes;

    public string CountText => TotalSwipes == 1 ? "1 swipe" : $"{TotalSwipes} swipes";
    public string CurrentSummary => Current?.GetSummary() ?? string.Empty;

    public SwipeViewModel() : this(null) { }

    public SwipeViewModel(
        ISwipeVoteRepository? repository,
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
        _lastSeen.Clear();
        TotalSwipes = 0;
        if (_repository is not null)
        {
            var votes = await _repository.GetForUserAsync(UserId);
            TotalSwipes = votes.Count;
            foreach (var vote in votes)
                _lastSeen[vote.CountryCode] = vote.VotedAt;
        }
        PickNext();
    }

    [RelayCommand]
    private Task Like() => VoteAsync(true);

    [RelayCommand]
    private Task Dislike() => VoteAsync(false);

    private async Task VoteAsync(bool liked)
    {
        var country = Current;
        if (country is null)
            return;

        Play(liked ? FeedbackCue.Like : FeedbackCue.Dislike);

        var now = DateTime.UtcNow;
        _lastSeen[country.Code] = now;
        TotalSwipes++;
        _telemetry?.RecordSwipe(liked);

        if (_repository is not null)
        {
            try
            {
                await _repository.AddVoteAsync(new SwipeVote
                {
                    UserId = UserId,
                    CountryCode = country.Code,
                    Liked = liked,
                    VotedAt = now
                });
            }
            catch
            {
            }
        }

        PickNext(country.Code);
    }

    private void PickNext(string? exclude = null)
    {
        if (_countries.Count == 0)
        {
            Current = null;
            return;
        }
        Current = CountrySelector.NextSwipe(_countries, _lastSeen, _random, exclude);
    }

    partial void OnTotalSwipesChanged(int value) => OnPropertyChanged(nameof(CountText));

    partial void OnCurrentChanged(Country? value) => OnPropertyChanged(nameof(CurrentSummary));

    private void Play(FeedbackCue cue)
    {
        if (_feedbackSettings.Enabled)
            _feedback?.Play(cue);
    }
}
