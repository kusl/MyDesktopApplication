using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class MatchViewModelTests
{
    private readonly IActionRecorder _recorder = Substitute.For<IActionRecorder>();

    [Fact]
    public void NewViewModel_HasTwoDistinctCountries()
    {
        var vm = new MatchViewModel();

        vm.Left.ShouldNotBeNull();
        vm.Right.ShouldNotBeNull();
        vm.Left.Code.ShouldNotBe(vm.Right.Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Pick_RecordsWinnerAndLoser(bool pickLeft)
    {
        var vm = new MatchViewModel(null, _recorder, reveal: TimeSpan.Zero);
        var winner = (pickLeft ? vm.Left : vm.Right)!.Code;
        var loser = (pickLeft ? vm.Right : vm.Left)!.Code;

        await (pickLeft ? vm.PickLeftCommand : vm.PickRightCommand).ExecuteAsync(null);

        _recorder.Received(1).Record(Arg.Is<MatchVote>(vote => vote.WinnerCode == winner && vote.LoserCode == loser));
        vm.TotalMatches.ShouldBe(1);
        vm.Choice.ShouldBe(MatchChoice.None);
    }

    [Fact]
    public void Pick_ShowsTheChoice_AndIgnoresMorePicksUntilTheNextPair()
    {
        var vm = new MatchViewModel(null, _recorder, reveal: TimeSpan.FromMinutes(5));
        var left = vm.Left;

        _ = vm.PickLeftCommand.ExecuteAsync(null);
        _ = vm.PickRightCommand.ExecuteAsync(null);

        vm.IsLeftChosen.ShouldBeTrue();
        vm.IsRightChosen.ShouldBeFalse();
        vm.Left.ShouldBe(left);
        _recorder.Received(1).Record(Arg.Any<MatchVote>());
    }

    [Fact]
    public async Task EveryTenthMatch_IsCelebrated()
    {
        var vm = new MatchViewModel(null, _recorder, reveal: TimeSpan.Zero);
        List<Celebration> celebrations = [];
        vm.Celebrated += (_, e) => celebrations.Add(e);

        for (var i = 0; i < 10; i++)
            await vm.PickLeftCommand.ExecuteAsync(null);

        celebrations.ShouldHaveSingleItem().Message.ShouldBe("10 matchups!");
    }
}
