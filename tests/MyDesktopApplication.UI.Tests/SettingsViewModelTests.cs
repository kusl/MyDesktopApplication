using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class SettingsViewModelTests
{
    [Fact]
    public void ToggleSound_FlipsSharedSetting()
    {
        var settings = new FeedbackSettings();
        var vm = new SettingsViewModel(null, null, null, null, null, settings);

        vm.SoundEnabled.ShouldBeTrue();
        vm.ToggleSoundCommand.Execute(null);

        vm.SoundEnabled.ShouldBeFalse();
        settings.Enabled.ShouldBeFalse();
    }

    [Fact]
    public async Task ConfirmReset_ClearsRepositoriesAndRaisesDataChanged()
    {
        var game = Substitute.For<IGameStateRepository>();
        game.GetOrCreateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new GameState { UserId = "default" }));
        var swipe = Substitute.For<ISwipeVoteRepository>();
        swipe.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<SwipeVote>>(new List<SwipeVote>()));
        var match = Substitute.For<IMatchVoteRepository>();
        match.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<MatchVote>>(new List<MatchVote>()));

        var vm = new SettingsViewModel(game, swipe, match, null);
        var raised = false;
        vm.DataChanged += (_, _) => raised = true;
        vm.RequestResetCommand.Execute(null);
        vm.IsResetConfirmationVisible.ShouldBeTrue();

        await ((IAsyncRelayCommand)vm.ConfirmResetCommand).ExecuteAsync(null);

        await swipe.Received(1).ClearAsync("default", Arg.Any<CancellationToken>());
        await match.Received(1).ClearAsync("default", Arg.Any<CancellationToken>());
        raised.ShouldBeTrue();
        vm.IsResetConfirmationVisible.ShouldBeFalse();
    }

    [Fact]
    public void BeginImport_ShowsConfirmation()
    {
        var vm = new SettingsViewModel(null, null, null, null);
        vm.BeginImport("{}");
        vm.IsImportConfirmationVisible.ShouldBeTrue();
    }

    [Fact]
    public void CanExchange_FalseWithoutService()
    {
        var vm = new SettingsViewModel(null, null, null, null);
        vm.CanExchange.ShouldBeFalse();
    }
}
