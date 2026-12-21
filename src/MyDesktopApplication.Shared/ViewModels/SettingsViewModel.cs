using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class SettingsViewModel : PageViewModel
{
    private const string UserId = "default";

    private readonly IGameStateRepository? _gameStateRepository;
    private readonly ISwipeVoteRepository? _swipeRepository;
    private readonly IMatchVoteRepository? _matchRepository;
    private readonly IDataExchangeService? _dataExchange;
    private readonly IGameTelemetry? _telemetry;
    private readonly FeedbackSettings _feedbackSettings;

    private string? _pendingImport;

    [ObservableProperty] private string _statusText = "";
    [ObservableProperty] private int _swipeCount;
    [ObservableProperty] private int _matchCount;
    [ObservableProperty] private bool _isResetConfirmationVisible;
    [ObservableProperty] private bool _isImportConfirmationVisible;

    public event EventHandler? DataChanged;

    public bool SoundEnabled
    {
        get => _feedbackSettings.Enabled;
        set
        {
            if (_feedbackSettings.Enabled == value)
                return;
            _feedbackSettings.Enabled = value;
            OnPropertyChanged();
        }
    }

    public bool CanExchange => _dataExchange is not null;
    public bool HasStatus => !string.IsNullOrEmpty(StatusText);

    public SettingsViewModel() : this(null, null, null, null) { }

    public SettingsViewModel(
        IGameStateRepository? gameStateRepository,
        ISwipeVoteRepository? swipeRepository,
        IMatchVoteRepository? matchRepository,
        IDataExchangeService? dataExchange,
        IGameTelemetry? telemetry = null,
        FeedbackSettings? feedbackSettings = null)
    {
        _gameStateRepository = gameStateRepository;
        _swipeRepository = swipeRepository;
        _matchRepository = matchRepository;
        _dataExchange = dataExchange;
        _telemetry = telemetry;
        _feedbackSettings = feedbackSettings ?? new FeedbackSettings();
    }

    partial void OnStatusTextChanged(string value) => OnPropertyChanged(nameof(HasStatus));

    public override Task InitializeAsync() => RefreshCountsAsync();

    public override Task ActivateAsync() => RefreshCountsAsync();

    private async Task RefreshCountsAsync()
    {
        if (_swipeRepository is not null)
            SwipeCount = (await _swipeRepository.GetForUserAsync(UserId)).Count;
        if (_matchRepository is not null)
            MatchCount = (await _matchRepository.GetForUserAsync(UserId)).Count;
    }

    [RelayCommand]
    private void ToggleSound() => SoundEnabled = !SoundEnabled;

    [RelayCommand]
    private void RequestReset() => IsResetConfirmationVisible = true;

    [RelayCommand]
    private void CancelReset() => IsResetConfirmationVisible = false;

    [RelayCommand]
    private async Task ConfirmReset()
    {
        IsResetConfirmationVisible = false;

        if (_swipeRepository is not null)
            await _swipeRepository.ClearAsync(UserId);
        if (_matchRepository is not null)
            await _matchRepository.ClearAsync(UserId);
        if (_gameStateRepository is not null)
        {
            var state = await _gameStateRepository.GetOrCreateAsync(UserId);
            state.Reset();
            await _gameStateRepository.SaveAsync(state);
        }

        _telemetry?.RecordGameReset();
        await RefreshCountsAsync();
        StatusText = "All progress reset.";
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task<string> BuildExportAsync()
        => _dataExchange is null ? Task.FromResult(string.Empty) : _dataExchange.ExportAsync(UserId);

    public void BeginImport(string json)
    {
        _pendingImport = json;
        IsImportConfirmationVisible = true;
    }

    [RelayCommand]
    private void CancelImport()
    {
        _pendingImport = null;
        IsImportConfirmationVisible = false;
    }

    [RelayCommand]
    private async Task ConfirmImport()
    {
        IsImportConfirmationVisible = false;
        if (_dataExchange is null || _pendingImport is null)
            return;

        try
        {
            var result = await _dataExchange.ImportAsync(UserId, _pendingImport);
            StatusText = $"Imported {result.SwipeVotes} swipes and {result.MatchVotes} matchups.";
            await RefreshCountsAsync();
            DataChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            StatusText = "Import failed: " + ex.Message;
        }
        finally
        {
            _pendingImport = null;
        }
    }
}
