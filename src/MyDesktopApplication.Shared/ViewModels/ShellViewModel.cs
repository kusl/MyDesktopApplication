using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class ShellViewModel : ObservableObject
{
    private const string QuizTab = "Quiz";

    private readonly IActionRecorder? _recorder;
    private readonly IContextSnapshotProvider? _contexts;
    private readonly FeedbackPlayer _feedback;
    private SynchronizationContext? _uiContext;
    private bool _initialized;

    [ObservableProperty] private PageViewModel? _currentPage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsQuiz))]
    [NotifyPropertyChangedFor(nameof(IsSwipe))]
    [NotifyPropertyChangedFor(nameof(IsMatch))]
    [NotifyPropertyChangedFor(nameof(IsRanks))]
    [NotifyPropertyChangedFor(nameof(IsSettings))]
    private string _currentTab = QuizTab;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNotice))]
    private string _notice = string.Empty;

    public ShellViewModel()
        : this(
            new CountryQuizViewModel(),
            new SwipeViewModel(),
            new MatchViewModel(),
            new RanksViewModel(),
            new SettingsViewModel())
    {
    }

    public ShellViewModel(
        CountryQuizViewModel quiz,
        SwipeViewModel swipe,
        MatchViewModel match,
        RanksViewModel ranks,
        SettingsViewModel settings,
        AppPreferences? preferences = null,
        FeedbackPlayer? feedback = null,
        IActionRecorder? recorder = null,
        IContextSnapshotProvider? contexts = null)
    {
        Quiz = quiz;
        Swipe = swipe;
        Match = match;
        Ranks = ranks;
        Settings = settings;
        Preferences = preferences ?? new AppPreferences();
        _feedback = feedback ?? new FeedbackPlayer(Preferences);
        _recorder = recorder;
        _contexts = contexts;

        Settings.DataChanged += OnDataChanged;
        if (_recorder is not null)
            _recorder.SaveFailed += OnSaveFailed;
        CurrentPage = Quiz;
    }

    public CountryQuizViewModel Quiz { get; }
    public SwipeViewModel Swipe { get; }
    public MatchViewModel Match { get; }
    public RanksViewModel Ranks { get; }
    public SettingsViewModel Settings { get; }
    public AppPreferences Preferences { get; }

    public bool IsQuiz => CurrentTab == QuizTab;
    public bool IsSwipe => CurrentTab == "Swipe";
    public bool IsMatch => CurrentTab == "Match";
    public bool IsRanks => CurrentTab == "Ranks";
    public bool IsSettings => CurrentTab == "Settings";
    public bool HasNotice => !string.IsNullOrEmpty(Notice);

    public async Task InitializeAsync()
    {
        if (_initialized)
            return;
        _initialized = true;
        _uiContext = SynchronizationContext.Current;

        await Preferences.LoadAsync();
        await Quiz.InitializeAsync();
        await Swipe.InitializeAsync();
        await Match.InitializeAsync();
        await Settings.InitializeAsync();
        _contexts?.Prefetch();
    }

    public void OnResumed()
    {
        Settings.RefreshReadiness();
        _contexts?.Prefetch();
    }

    public Task FlushAsync()
        => Task.WhenAll(_recorder?.FlushAsync() ?? Task.CompletedTask, Preferences.FlushAsync());

    public void OnButtonPressed() => _feedback.Play(FeedbackCue.Tap);

    public bool TryGoBack()
    {
        if (Settings.IsResetConfirmationVisible)
        {
            Settings.CancelResetCommand.Execute(null);
            return true;
        }

        if (Settings.IsImportConfirmationVisible)
        {
            Settings.CancelImportCommand.Execute(null);
            return true;
        }

        if (Quiz.IsResetConfirmationVisible)
        {
            Quiz.CancelResetGameCommand.Execute(null);
            return true;
        }

        if (IsQuiz)
            return false;

        NavigateCommand.Execute(QuizTab);
        return true;
    }

    [RelayCommand]
    private void DismissNotice() => Notice = string.Empty;

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Navigate(string key)
    {
        PageViewModel page = key switch
        {
            "Swipe" => Swipe,
            "Match" => Match,
            "Ranks" => Ranks,
            "Settings" => Settings,
            _ => Quiz
        };

        CurrentTab = key;
        CurrentPage = page;
        await page.ActivateAsync();
    }

    private async void OnDataChanged(object? sender, EventArgs e)
    {
        await Quiz.ReloadStateAsync();
        await Swipe.ReloadAsync();
        await Match.ReloadAsync();
        await Ranks.RefreshAsync();
    }

    private void OnSaveFailed(object? sender, EventArgs e)
    {
        const string message = "Your last action could not be saved. Check the free space on this device.";
        if (_uiContext is { } context)
            context.Post(_ => Notice = message, null);
        else
            Notice = message;
    }
}
