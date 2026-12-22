using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class AppPreferencesTests
{
    private readonly IAppSettingsRepository _repository = Substitute.For<IAppSettingsRepository>();

    [Fact]
    public async Task Load_AppliesSavedSettingsWithoutSavingThemAgain()
    {
        _repository.GetOrCreateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new AppSettings { SoundEnabled = false, ReduceMotion = true }));
        var preferences = new AppPreferences(_repository);

        await preferences.LoadAsync();
        await preferences.FlushAsync();

        preferences.SoundEnabled.ShouldBeFalse();
        preferences.ReduceMotion.ShouldBeTrue();
        preferences.HapticsEnabled.ShouldBeTrue();
        await _repository.DidNotReceive().SaveAsync(Arg.Any<AppSettings>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Change_IsSaved()
    {
        var preferences = new AppPreferences(_repository) { CaptureContextEnabled = false };

        await preferences.FlushAsync();

        await _repository.Received(1).SaveAsync(
            Arg.Is<AppSettings>(settings => !settings.CaptureContextEnabled && settings.SoundEnabled),
            Arg.Any<CancellationToken>());
    }
}
