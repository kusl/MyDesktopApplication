using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class RanksViewModelTests
{
    [Fact]
    public async Task RefreshAsync_BuildsRowsRankedByPreference()
    {
        var now = DateTime.UtcNow;
        var swipe = Substitute.For<ISwipeVoteRepository>();
        swipe.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<SwipeVote>>(new List<SwipeVote>
            {
                new() { CountryCode = "FRA", Liked = true, VotedAt = now },
                new() { CountryCode = "DEU", Liked = false, VotedAt = now }
            }));

        var match = Substitute.For<IMatchVoteRepository>();
        match.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<MatchVote>>(new List<MatchVote>
            {
                new() { WinnerCode = "FRA", LoserCode = "DEU", VotedAt = now }
            }));

        var vm = new RanksViewModel(swipe, match);
        await vm.RefreshAsync();

        vm.SwipeRows.Count.ShouldBe(2);
        vm.SwipeRows[0].Country.Code.ShouldBe("FRA");
        vm.SwipeEmpty.ShouldBeFalse();

        vm.MatchRows.Count.ShouldBe(2);
        vm.MatchRows[0].Country.Code.ShouldBe("FRA");
    }

    [Fact]
    public async Task RefreshAsync_EmptyWhenNoVotes()
    {
        var swipe = Substitute.For<ISwipeVoteRepository>();
        swipe.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<SwipeVote>>(new List<SwipeVote>()));
        var match = Substitute.For<IMatchVoteRepository>();
        match.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<MatchVote>>(new List<MatchVote>()));

        var vm = new RanksViewModel(swipe, match);
        await vm.RefreshAsync();

        vm.SwipeEmpty.ShouldBeTrue();
        vm.MatchEmpty.ShouldBeTrue();
    }

    [Fact]
    public void ShowMatchTab_TogglesView()
    {
        var vm = new RanksViewModel(null, null);
        vm.ShowSwipe.ShouldBeTrue();

        vm.ShowMatchTabCommand.Execute(null);

        vm.ShowSwipe.ShouldBeFalse();
        vm.ShowMatch.ShouldBeTrue();
    }
}
