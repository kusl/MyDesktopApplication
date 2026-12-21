using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class MatchViewModelTests
{
    private static IMatchVoteRepository EmptyRepository()
    {
        var repo = Substitute.For<IMatchVoteRepository>();
        repo.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<MatchVote>>(new List<MatchVote>()));
        return repo;
    }

    [Fact]
    public void NewViewModel_HasTwoDistinctCountries()
    {
        var vm = new MatchViewModel();
        vm.Left.ShouldNotBeNull();
        vm.Right.ShouldNotBeNull();
        vm.Left!.Code.ShouldNotBe(vm.Right!.Code);
    }

    [Fact]
    public async Task PickLeft_RecordsLeftAsWinner()
    {
        var repo = EmptyRepository();
        var vm = new MatchViewModel(repo);
        var left = vm.Left;
        var right = vm.Right;

        await ((IAsyncRelayCommand)vm.PickLeftCommand).ExecuteAsync(null);

        await repo.Received(1).AddVoteAsync(
            Arg.Is<MatchVote>(v => v.WinnerCode == left!.Code && v.LoserCode == right!.Code),
            Arg.Any<CancellationToken>());
        vm.TotalMatches.ShouldBe(1);
    }

    [Fact]
    public async Task PickRight_RecordsRightAsWinner()
    {
        var repo = EmptyRepository();
        var vm = new MatchViewModel(repo);
        var left = vm.Left;
        var right = vm.Right;

        await ((IAsyncRelayCommand)vm.PickRightCommand).ExecuteAsync(null);

        await repo.Received(1).AddVoteAsync(
            Arg.Is<MatchVote>(v => v.WinnerCode == right!.Code && v.LoserCode == left!.Code),
            Arg.Any<CancellationToken>());
    }
}
