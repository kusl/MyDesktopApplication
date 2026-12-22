using System.ComponentModel;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;

namespace MyDesktopApplication.Shared.ViewModels;

public partial class SettingsViewModel : PageViewModel, ICelebrationSource
{
    private readonly IQuizAnswerRepository? _answers;
    private readonly ISwipeVoteRepository? _swipes;
    private readonly IMatchVoteRepository? _matches;
    private readonly IDataExchangeService? _jsonExchange;
    private readonly ISqliteBackupService? _sqliteBackup;
    private readonly IHistoryResetService? _reset;
    private readonly IActionRecorder? _recorder;
    private readonly IContextSnapshotProvider? _contexts;
    private readonly IPermissionService? _permissions;
    private readonly FeedbackPlayer _feedback;
    private readonly TimeProvider _clock;

    private byte[]? _pendingImport;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatus))]
    private string _statusText = string.Empty;

    [ObservableProperty] private bool _isStatusError;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private int _answerCount;
    [ObservableProperty] private int _swipeCount;
    [ObservableProperty] private int _matchCount;
    [ObservableProperty] private bool _isResetConfirmationVisible;
    [ObservableProperty] private bool _isImportConfirmationVisible;
    [ObservableProperty] private IReadOnlyList<ReadinessItem> _readiness = [];
    [ObservableProperty] private bool _canRequestPermissions;
    [ObservableProperty] private bool _canOpenSystemSettings;

    public SettingsViewModel() : this(null)
    {
    }

    public SettingsViewModel(
        IQuizAnswerRepository? answers,
        ISwipeVoteRepository? swipes = null,
        IMatchVoteRepository? matches = null,
        IDataExchangeService? jsonExchange = null,
        ISqliteBackupService? sqliteBackup = null,
        IHistoryResetService? reset = null,
        IActionRecorder? recorder = null,
        IContextSnapshotProvider? contexts = null,
        IPermissionService? permissions = null,
        AppPreferences? preferences = null,
        FeedbackPlayer? feedback = null,
        TimeProvider? clock = null)
    {
        _answers = answers;
        _swipes = swipes;
        _matches = matches;
        _jsonExchange = jsonExchange;
        _sqliteBackup = sqliteBackup;
        _reset = reset;
        _recorder = recorder;
        _contexts = contexts;
        _permissions = permissions;
        _clock = clock ?? TimeProvider.System;
        Preferences = preferences ?? new AppPreferences();
        _feedback = feedback ?? new FeedbackPlayer(Preferences);
        Preferences.PropertyChanged += OnPreferenceChanged;
    }

    public event EventHandler? DataChanged;
    public event EventHandler<Celebration>? Celebrated;

    public AppPreferences Preferences { get; }
    public bool HasStatus => !string.IsNullOrEmpty(StatusText);
    public bool CanExchange => _jsonExchange is not null && _sqliteBackup is not null;

    public override Task InitializeAsync() => ActivateAsync();

    public override async Task ActivateAsync()
    {
        RefreshReadiness();
        await FlushAsync();
        await RefreshCountsAsync();
    }

    public void RefreshReadiness()
    {
        if (_contexts is not null)
            Readiness = ReadinessItem.From(_contexts.GetReadiness());

        var isMissing = _permissions is { IsSupported: true, HasMissingPermissions: true } && Preferences.CaptureContextEnabled;
        CanRequestPermissions = isMissing;
        CanOpenSystemSettings = isMissing && Preferences.PermissionsAsked;
    }

    public string CreateExportName(BackupFormat format) => format.CreateFileName(_clock.GetUtcNow());

    public async Task<byte[]> BuildExportAsync(BackupFormat format)
    {
        await FlushAsync();
        return format == BackupFormat.Json
            ? await Task.Run(BuildJsonAsync)
            : await Task.Run(BuildDatabaseAsync);
    }

    public void ReportExported(string fileName)
    {
        ShowStatus($"Exported to {fileName}.");
        _feedback.Play(FeedbackCue.Success);
        Celebrated?.Invoke(this, new Celebration("Backup saved!", 2));
    }

    public void ReportProblem(string message)
    {
        ShowStatus(message, isError: true);
        _feedback.Play(FeedbackCue.Incorrect);
    }

    public void BeginImport(byte[] content)
    {
        _pendingImport = content;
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
        if (_pendingImport is not { } content || _jsonExchange is null || _sqliteBackup is null)
            return;

        _pendingImport = null;
        IsBusy = true;
        try
        {
            await FlushAsync();
            var outcome = await Task.Run(() => ImportAsync(content));
            var isImported = outcome switch
            {
                ImportSummary summary => ReportImported(summary),
                ImportRejected rejected => ReportRejected(rejected)
            };

            if (isImported)
            {
                await RefreshCountsAsync();
                DataChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            ReportProblem("Import failed, and nothing was changed: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void RequestReset() => IsResetConfirmationVisible = true;

    [RelayCommand]
    private void CancelReset() => IsResetConfirmationVisible = false;

    [RelayCommand]
    private async Task ConfirmReset()
    {
        IsResetConfirmationVisible = false;
        if (_reset is null)
            return;

        IsBusy = true;
        try
        {
            await FlushAsync();
            var deleted = await Task.Run(() => _reset.DeleteAllAsync(UserId));
            await RefreshCountsAsync();
            ShowStatus(deleted == 1 ? "Deleted 1 record. Fresh start!" : $"Deleted {deleted:N0} records. Fresh start!");
            DataChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            ReportProblem("Reset failed, and nothing was deleted: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task RequestPermissions()
    {
        if (_permissions is null)
            return;

        await _permissions.RequestAsync();
        Preferences.PermissionsAsked = true;
        RefreshReadiness();
        _contexts?.Prefetch();
    }

    [RelayCommand]
    private void OpenSystemSettings() => _permissions?.OpenSystemSettings();

    private async Task<byte[]> BuildJsonAsync()
    {
        if (_jsonExchange is null)
            throw new InvalidOperationException("JSON export is not available.");
        return Encoding.UTF8.GetBytes(await _jsonExchange.ExportAsync(UserId));
    }

    private async Task<byte[]> BuildDatabaseAsync()
    {
        if (_sqliteBackup is null)
            throw new InvalidOperationException("Database export is not available.");
        using var buffer = new MemoryStream();
        await _sqliteBackup.ExportAsync(buffer);
        return buffer.ToArray();
    }

    private async Task<ImportOutcome> ImportAsync(byte[] content)
    {
        if (!SqliteFileSignature.Matches(content))
        {
            using var reader = new StreamReader(new MemoryStream(content), Encoding.UTF8);
            return await _jsonExchange!.ImportAsync(UserId, await reader.ReadToEndAsync());
        }

        using var source = new MemoryStream(content);
        return await _sqliteBackup!.ImportAsync(UserId, source);
    }

    private bool ReportImported(ImportSummary summary)
    {
        var (added, skipped) = summary.Total;
        ShowStatus(added == 0
            ? $"Nothing new in this file. All {skipped:N0} records were already here."
            : $"Added {summary.QuizAnswers.Added:N0} answers, {summary.SwipeVotes.Added:N0} swipes and "
                + $"{summary.MatchVotes.Added:N0} matchups. {skipped:N0} were already here.");
        _feedback.Play(FeedbackCue.Success);
        Celebrated?.Invoke(this, new Celebration("Import complete!", 2));
        return true;
    }

    private bool ReportRejected(ImportRejected rejected)
    {
        ReportProblem(rejected.Reason);
        return false;
    }

    private void ShowStatus(string text, bool isError = false)
    {
        IsStatusError = isError;
        StatusText = text;
    }

    private Task FlushAsync() => _recorder?.FlushAsync() ?? Task.CompletedTask;

    private async Task RefreshCountsAsync()
    {
        if (_answers is not null)
            AnswerCount = await _answers.CountAsync(UserId);
        if (_swipes is not null)
            SwipeCount = await _swipes.CountAsync(UserId);
        if (_matches is not null)
            MatchCount = await _matches.CountAsync(UserId);
    }

    private void OnPreferenceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(AppPreferences.CaptureContextEnabled) or nameof(AppPreferences.PermissionsAsked))
            RefreshReadiness();
    }
}
