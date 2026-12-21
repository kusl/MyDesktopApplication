using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class ShellViewModel : ObservableObject
{
    private readonly IFeedbackService? _feedback;
    private readonly FeedbackSettings _feedbackSettings;
    private bool _initialized;

    public CountryQuizViewModel Quiz { get; }
    public SwipeViewModel Swipe { get; }
    public MatchViewModel Match { get; }
    public RanksViewModel Ranks { get; }
    public SettingsViewModel Settings { get; }

    [ObservableProperty] private PageViewModel? _currentPage;
    [ObservableProperty] private string _currentTab = "Quiz";

    public bool IsQuiz => CurrentTab == "Quiz";
    public bool IsSwipe => CurrentTab == "Swipe";
    public bool IsMatch => CurrentTab == "Match";
    public bool IsRanks => CurrentTab == "Ranks";
    public bool IsSettings => CurrentTab == "Settings";

    public ShellViewModel()
        : this(new CountryQuizViewModel(), new SwipeViewModel(), new MatchViewModel(), new RanksViewModel(), new SettingsViewModel())
    {
    }

    public ShellViewModel(
        CountryQuizViewModel quiz,
        SwipeViewModel swipe,
        MatchViewModel match,
        RanksViewModel ranks,
        SettingsViewModel settings,
        IFeedbackService? feedback = null,
        FeedbackSettings? feedbackSettings = null)
    {
        Quiz = quiz;
        Swipe = swipe;
        Match = match;
        Ranks = ranks;
        Settings = settings;
        _feedback = feedback;
        _feedbackSettings = feedbackSettings ?? new FeedbackSettings();

        Settings.DataChanged += OnDataChanged;
        CurrentPage = Quiz;
    }

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;
        _initialized = true;

        await Quiz.InitializeAsync();
        await Swipe.InitializeAsync();
        await Match.InitializeAsync();
        await Settings.InitializeAsync();

        CurrentTab = "Quiz";
        CurrentPage = Quiz;
    }

    [RelayCommand]
    private async Task Navigate(string key)
    {
        CurrentTab = key;
        CurrentPage = key switch
        {
            "Swipe" => Swipe,
            "Match" => Match,
            "Ranks" => Ranks,
            "Settings" => Settings,
            _ => Quiz
        };

        if (CurrentPage is not null)
            await CurrentPage.ActivateAsync();
    }

    public void OnButtonPressed()
    {
        if (_feedbackSettings.Enabled)
            _feedback?.Play(FeedbackCue.Tap);
    }

    private async void OnDataChanged(object? sender, EventArgs e)
    {
        await Quiz.ReloadStateAsync();
        await Swipe.ReloadAsync();
        await Match.ReloadAsync();
        await Ranks.RefreshAsync();
    }

    partial void OnCurrentTabChanged(string value)
    {
        OnPropertyChanged(nameof(IsQuiz));
        OnPropertyChanged(nameof(IsSwipe));
        OnPropertyChanged(nameof(IsMatch));
        OnPropertyChanged(nameof(IsRanks));
        OnPropertyChanged(nameof(IsSettings));
    }
}
