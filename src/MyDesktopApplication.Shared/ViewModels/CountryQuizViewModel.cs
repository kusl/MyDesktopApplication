using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Data;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class CountryQuizViewModel : PageViewModel, ICelebrationSource
{
    private const int FirstMilestone = 3;
    private const int SecondMilestone = 5;
    private const int MilestoneInterval = 10;
    private const int MaxPairAttempts = 200;

    private readonly IGameStateRepository? _gameStateRepository;
    private readonly IActionRecorder? _recorder;
    private readonly IGameTelemetry? _telemetry;
    private readonly IContextSnapshotProvider? _contexts;
    private readonly FeedbackPlayer _feedback;
    private readonly Random _random = new();
    private readonly IReadOnlyList<Country> _countries = CountryData.GetAllCountries();
    private GameState _gameState = new();
    private Country? _correctCountry;
    private bool _restoring;

    [ObservableProperty] private string _questionText = string.Empty;
    [ObservableProperty] private Country? _country1;
    [ObservableProperty] private Country? _country2;
    [ObservableProperty] private string _country1Value = string.Empty;
    [ObservableProperty] private string _country2Value = string.Empty;
    [ObservableProperty] private string _resultMessage = string.Empty;
    [ObservableProperty] private IReadOnlyList<CountryFact> _country1Facts = [];
    [ObservableProperty] private IReadOnlyList<CountryFact> _country2Facts = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCountry1Correct))]
    [NotifyPropertyChangedFor(nameof(IsCountry1Wrong))]
    [NotifyPropertyChangedFor(nameof(IsCountry2Correct))]
    [NotifyPropertyChangedFor(nameof(IsCountry2Wrong))]
    [NotifyPropertyChangedFor(nameof(IsWrongAnswer))]
    private bool _hasAnswered;

    [ObservableProperty] private bool _isCorrectAnswer;
    [ObservableProperty] private int _selectedCountry;
    [ObservableProperty] private int _currentScore;
    [ObservableProperty] private int _highScore;
    [ObservableProperty] private int _currentStreak;
    [ObservableProperty] private int _bestStreak;
    [ObservableProperty] private QuestionType _selectedQuestionType = QuestionType.Population;
    [ObservableProperty] private bool _isResetConfirmationVisible;

    public CountryQuizViewModel() : this(null)
    {
    }

    public CountryQuizViewModel(
        IGameStateRepository? gameStateRepository,
        IActionRecorder? recorder = null,
        IGameTelemetry? telemetry = null,
        IContextSnapshotProvider? contexts = null,
        AppPreferences? preferences = null,
        FeedbackPlayer? feedback = null)
    {
        _gameStateRepository = gameStateRepository;
        _recorder = recorder;
        _telemetry = telemetry;
        _contexts = contexts;
        Preferences = preferences ?? new AppPreferences();
        _feedback = feedback ?? new FeedbackPlayer(Preferences);
        QuestionTypes = Enum.GetValues<QuestionType>();
        Options = [.. QuestionTypes.Select(type => new QuestionTypeOption(type, SelectQuestionType))];
        SyncOptions();
        GenerateNewQuestion();
    }

    public event EventHandler<Celebration>? Celebrated;

    public AppPreferences Preferences { get; }
    public IReadOnlyList<QuestionType> QuestionTypes { get; }
    public IReadOnlyList<QuestionTypeOption> Options { get; }

    public bool IsCountry1Correct => HasAnswered && Country1 is not null && Country1 == _correctCountry;
    public bool IsCountry1Wrong => HasAnswered && SelectedCountry == 1 && !IsCountry1Correct;
    public bool IsCountry2Correct => HasAnswered && Country2 is not null && Country2 == _correctCountry;
    public bool IsCountry2Wrong => HasAnswered && SelectedCountry == 2 && !IsCountry2Correct;
    public bool IsWrongAnswer => HasAnswered && !IsCorrectAnswer;

    public string ScoreText => $"{_gameState.TotalCorrect:N0}/{_gameState.TotalAnswered:N0}";
    public string AccuracyText => _gameState.TotalAnswered > 0 ? $"{_gameState.AccuracyPercentage:F0}%" : "–";
    public double AccuracyShare => _gameState.Accuracy;

    public override async Task InitializeAsync()
    {
        await ReloadStateAsync();
        GenerateNewQuestion();
    }

    public override Task ActivateAsync()
    {
        _contexts?.Prefetch();
        return Task.CompletedTask;
    }

    public async Task ReloadStateAsync()
    {
        if (_gameStateRepository is null)
            return;

        _gameState = await _gameStateRepository.GetOrCreateAsync(UserId);
        SyncScores();

        if (_gameState.SelectedQuestionType is { } saved && saved != SelectedQuestionType)
        {
            _restoring = true;
            SelectedQuestionType = saved;
            _restoring = false;
        }
    }

    partial void OnSelectedQuestionTypeChanged(QuestionType value)
    {
        SyncOptions();
        GenerateNewQuestion();
        if (_restoring)
            return;

        _gameState.SelectedQuestionType = value;
        _recorder?.Save(_gameState);
    }

    [RelayCommand]
    private void SelectCountry(string number)
    {
        if (!int.TryParse(number, out var selected) || selected is not (1 or 2))
            return;
        if (HasAnswered || Country1 is null || Country2 is null || _correctCountry is null)
            return;

        var choice = selected == 1 ? Country1 : Country2;
        var isCorrect = choice == _correctCountry;
        var previousBest = _gameState.BestStreak;

        SelectedCountry = selected;
        IsCorrectAnswer = isCorrect;
        Country1Value = SelectedQuestionType.FormatValue(SelectedQuestionType.GetValue(Country1));
        Country2Value = SelectedQuestionType.FormatValue(SelectedQuestionType.GetValue(Country2));
        Country1Facts = CountryFact.For(Country1);
        Country2Facts = CountryFact.For(Country2);
        HasAnswered = true;

        _gameState.RecordAnswer(isCorrect);
        _gameState.SelectedQuestionType = SelectedQuestionType;
        _telemetry?.RecordAnswer(isCorrect, SelectedQuestionType);
        _recorder?.Record(
            new QuizAnswer
            {
                UserId = UserId,
                QuestionType = SelectedQuestionType,
                Country1Code = Country1.Code,
                Country2Code = Country2.Code,
                SelectedCode = choice.Code,
                CorrectCode = _correctCountry.Code,
                IsCorrect = isCorrect,
                AnsweredAt = DateTimeOffset.UtcNow
            },
            _gameState);

        SyncScores();
        React(isCorrect, previousBest);
    }

    [RelayCommand]
    private void NextRound() => GenerateNewQuestion();

    [RelayCommand]
    private void RequestResetGame() => IsResetConfirmationVisible = true;

    [RelayCommand]
    private void CancelResetGame() => IsResetConfirmationVisible = false;

    [RelayCommand]
    private void ConfirmResetGame()
    {
        IsResetConfirmationVisible = false;
        _gameState.Reset();
        _telemetry?.RecordGameReset();
        _recorder?.Save(_gameState);
        SyncScores();
        GenerateNewQuestion();
    }

    private void React(bool isCorrect, int previousBest)
    {
        if (!isCorrect)
        {
            ResultMessage = MotivationalMessages.GetIncorrectMessage();
            _feedback.Play(FeedbackCue.Incorrect);
            return;
        }

        var streak = _gameState.CurrentStreak;
        if (!IsMilestone(streak))
        {
            ResultMessage = MotivationalMessages.GetCorrectMessage();
            _feedback.Play(FeedbackCue.Correct);
            Celebrated?.Invoke(this, new Celebration("Correct!"));
            return;
        }

        ResultMessage = previousBest > 0 && streak > previousBest
            ? MotivationalMessages.GetNewBestMessage(streak)
            : MotivationalMessages.GetStreakMessage(streak);
        _feedback.Play(FeedbackCue.Milestone);
        Celebrated?.Invoke(this, new Celebration($"{streak} in a row!", streak >= MilestoneInterval ? 4 : 3));
    }

    private static bool IsMilestone(int streak)
        => streak is FirstMilestone or SecondMilestone || (streak > 0 && streak % MilestoneInterval == 0);

    private void SelectQuestionType(QuestionType type) => SelectedQuestionType = type;

    private void SyncOptions()
    {
        foreach (var option in Options)
            option.IsSelected = option.Type == SelectedQuestionType;
    }

    private void SyncScores()
    {
        CurrentScore = _gameState.CurrentScore;
        HighScore = _gameState.HighScore;
        CurrentStreak = _gameState.CurrentStreak;
        BestStreak = _gameState.BestStreak;
        OnPropertyChanged(nameof(ScoreText));
        OnPropertyChanged(nameof(AccuracyText));
        OnPropertyChanged(nameof(AccuracyShare));
    }

    private void GenerateNewQuestion()
    {
        HasAnswered = false;
        SelectedCountry = 0;
        IsCorrectAnswer = false;
        ResultMessage = string.Empty;
        Country1Value = string.Empty;
        Country2Value = string.Empty;
        Country1Facts = [];
        Country2Facts = [];
        QuestionText = SelectedQuestionType.GetQuestion();

        (Country1, Country2) = PickPair();
        _correctCountry = SelectedQuestionType.GetValue(Country1) >= SelectedQuestionType.GetValue(Country2)
            ? Country1
            : Country2;
        _telemetry?.RecordQuestionGenerated(SelectedQuestionType);
    }

    private (Country First, Country Second) PickPair()
    {
        var first = _countries[0];
        var second = _countries[1];
        for (var attempt = 0; attempt < MaxPairAttempts; attempt++)
        {
            first = _countries[_random.Next(_countries.Count)];
            second = _countries[_random.Next(_countries.Count)];
            if (first != second && Describe(first) != Describe(second))
                break;
        }

        return (first, second);
    }

    private string Describe(Country country)
        => SelectedQuestionType.FormatValue(SelectedQuestionType.GetValue(country));
}
