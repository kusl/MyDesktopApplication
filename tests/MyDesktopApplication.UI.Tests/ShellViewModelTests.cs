using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class ShellViewModelTests
{
    [Fact]
    public async Task Navigate_ChangesThePage_AndBackReturnsToTheQuiz()
    {
        var shell = new ShellViewModel();

        await shell.NavigateCommand.ExecuteAsync("Ranks");
        shell.IsRanks.ShouldBeTrue();
        shell.CurrentPage.ShouldBe(shell.Ranks);

        shell.TryGoBack().ShouldBeTrue();
        shell.CurrentPage.ShouldBe(shell.Quiz);
        shell.TryGoBack().ShouldBeFalse();
    }

    [Fact]
    public void Back_ClosesAConfirmationFirst()
    {
        var shell = new ShellViewModel();
        shell.Settings.RequestResetCommand.Execute(null);

        shell.TryGoBack().ShouldBeTrue();

        shell.Settings.IsResetConfirmationVisible.ShouldBeFalse();
    }

    [Fact]
    public void FailedSave_ShowsANotice()
    {
        var recorder = Substitute.For<IActionRecorder>();
        var shell = new ShellViewModel(
            new CountryQuizViewModel(),
            new SwipeViewModel(),
            new MatchViewModel(),
            new RanksViewModel(),
            new SettingsViewModel(),
            recorder: recorder);

        recorder.SaveFailed += Raise.Event();

        shell.HasNotice.ShouldBeTrue();
        shell.DismissNoticeCommand.Execute(null);
        shell.HasNotice.ShouldBeFalse();
    }
}
