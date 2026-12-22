using CommunityToolkit.Mvvm.ComponentModel;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Shared.Services;

public sealed partial class AppPreferences : ObservableObject, ICaptureConsent
{
    private const string UserId = "default";

    private readonly IAppSettingsRepository? _repository;
    private readonly IGameTelemetry? _telemetry;
    private bool _loading;
    private Task _pendingSave = Task.CompletedTask;

    [ObservableProperty] private bool _soundEnabled = true;
    [ObservableProperty] private bool _hapticsEnabled = true;
    [ObservableProperty] private bool _reduceMotion;
    [ObservableProperty] private bool _captureContextEnabled = true;
    [ObservableProperty] private bool _permissionsAsked;

    public AppPreferences(IAppSettingsRepository? repository = null, IGameTelemetry? telemetry = null)
    {
        _repository = repository;
        _telemetry = telemetry;
    }

    public async Task LoadAsync()
    {
        if (_repository is null)
            return;

        AppSettings settings;
        try
        {
            settings = await _repository.GetOrCreateAsync(UserId);
        }
        catch (Exception)
        {
            _telemetry?.RecordSaveFailed(nameof(AppSettings));
            return;
        }

        _loading = true;
        SoundEnabled = settings.SoundEnabled;
        HapticsEnabled = settings.HapticsEnabled;
        ReduceMotion = settings.ReduceMotion;
        CaptureContextEnabled = settings.CaptureContextEnabled;
        PermissionsAsked = settings.PermissionsAsked;
        _loading = false;
    }

    public Task FlushAsync() => _pendingSave;

    partial void OnSoundEnabledChanged(bool value) => Persist(nameof(SoundEnabled), value);

    partial void OnHapticsEnabledChanged(bool value) => Persist(nameof(HapticsEnabled), value);

    partial void OnReduceMotionChanged(bool value) => Persist(nameof(ReduceMotion), value);

    partial void OnCaptureContextEnabledChanged(bool value) => Persist(nameof(CaptureContextEnabled), value);

    partial void OnPermissionsAskedChanged(bool value) => Persist(nameof(PermissionsAsked), value);

    private void Persist(string name, bool value)
    {
        if (_loading)
            return;

        _telemetry?.RecordSettingChanged(name, value);
        if (_repository is null)
            return;

        var snapshot = new AppSettings
        {
            UserId = UserId,
            SoundEnabled = SoundEnabled,
            HapticsEnabled = HapticsEnabled,
            ReduceMotion = ReduceMotion,
            CaptureContextEnabled = CaptureContextEnabled,
            PermissionsAsked = PermissionsAsked
        };
        var previous = _pendingSave;
        _pendingSave = Task.Run(() => SaveAsync(previous, snapshot));
    }

    private async Task SaveAsync(Task previous, AppSettings snapshot)
    {
        await previous.ConfigureAwait(false);
        try
        {
            await _repository!.SaveAsync(snapshot).ConfigureAwait(false);
        }
        catch (Exception)
        {
            _telemetry?.RecordSaveFailed(nameof(AppSettings));
        }
    }
}
