using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class RanksViewModelTests
{
    [Fact]
    public async Task Refresh_BuildsRowsRankedByPreference()
    {
        var vm = new RanksViewModel(
            Fakes.Swipes(Fakes.Swipe("DEU", false), Fakes.Swipe("FRA", true)),
            Fakes.Matches(Fakes.Match("FRA", "DEU")));

        await vm.RefreshAsync();

        vm.SwipeEmpty.ShouldBeFalse();
        vm.SwipeRows.Select(row => row.Country.Code).ShouldBe(["FRA", "DEU"]);
        vm.SwipeRows[0].Detail.ShouldBe("1 like · 0 dislikes");
        vm.SwipeRows[0].IsGold.ShouldBeTrue();
        vm.SwipeRows[1].IsSilver.ShouldBeTrue();
        vm.MatchRows.Select(row => row.Country.Code).ShouldBe(["FRA", "DEU"]);
        vm.MatchRows[0].Detail.ShouldBe("won 1 of 1");
        vm.MatchRows[1].Detail.ShouldBe("won 0 of 1");
    }

    [Fact]
    public async Task Refresh_ScalesEveryMeterBetweenZeroAndOne()
    {
        var vm = new RanksViewModel(
            Fakes.Swipes(Fakes.Swipe("DEU", false), Fakes.Swipe("FRA", true), Fakes.Swipe("JPN", true)),
            Fakes.Matches());

        await vm.RefreshAsync();

        vm.SwipeRows[0].Share.ShouldBe(1);
        vm.SwipeRows.ShouldAllBe(row => row.Share > 0 && row.Share <= 1);
    }

    [Fact]
    public async Task Refresh_FillsTheLeadersMeterCompletely_WhenRatingsAreFractional()
    {
        var vm = new RanksViewModel(
            Fakes.Swipes(),
            Fakes.Matches(Fakes.Match("FRA", "DEU"), Fakes.Match("DEU", "FRA"), Fakes.Match("DEU", "FRA")));

        await vm.RefreshAsync();

        vm.MatchRows.Select(row => row.Country.Code).ShouldBe(["DEU", "FRA"]);
        vm.MatchRows[0].Share.ShouldBe(1);
        vm.MatchRows[1].Share.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Refresh_IsEmptyWithoutVotes()
    {
        var vm = new RanksViewModel(Fakes.Swipes(), Fakes.Matches());

        await vm.RefreshAsync();

        vm.SwipeEmpty.ShouldBeTrue();
        vm.MatchEmpty.ShouldBeTrue();
    }

    [Fact]
    public async Task Activate_WaitsForUnsavedVotes()
    {
        var recorder = Substitute.For<IActionRecorder>();

        await new RanksViewModel(Fakes.Swipes(), Fakes.Matches(), recorder).ActivateAsync();

        await recorder.Received(1).FlushAsync();
    }

    [Fact]
    public void ShowMatchTab_TogglesView()
    {
        var vm = new RanksViewModel();
        vm.ShowSwipe.ShouldBeTrue();

        vm.ShowMatchTabCommand.Execute(null);

        vm.ShowSwipe.ShouldBeFalse();
        vm.ShowMatch.ShouldBeTrue();
    }

    [Fact]
    public async Task Toggle_ExpandsOneRowWithEveryFact()
    {
        var vm = new RanksViewModel(Fakes.Swipes(Fakes.Swipe("DEU", false), Fakes.Swipe("FRA", true)), Fakes.Matches());
        await vm.RefreshAsync();

        vm.SwipeRows[0].ToggleCommand.Execute(null);

        vm.SwipeRows[0].IsExpanded.ShouldBeTrue();
        vm.SwipeRows[1].IsExpanded.ShouldBeFalse();
        vm.SwipeRows[0].Facts.Count.ShouldBe(8);
    }
}
