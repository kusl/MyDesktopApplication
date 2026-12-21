using CommunityToolkit.Mvvm.Input;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class SwipeViewModelTests
{
    private static ISwipeVoteRepository EmptyRepository()
    {
        var repo = Substitute.For<ISwipeVoteRepository>();
        repo.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<SwipeVote>>(new List<SwipeVote>()));
        return repo;
    }

    [Fact]
    public void NewViewModel_HasCurrentCountry()
    {
        var vm = new SwipeViewModel();
        vm.Current.ShouldNotBeNull();
    }

    [Fact]
    public async Task Like_RecordsLikedVote_AndAdvances()
    {
        var repo = EmptyRepository();
        var vm = new SwipeViewModel(repo);
        var first = vm.Current;

        await ((IAsyncRelayCommand)vm.LikeCommand).ExecuteAsync(null);

        await repo.Received(1).AddVoteAsync(
            Arg.Is<SwipeVote>(v => v.CountryCode == first!.Code && v.Liked),
            Arg.Any<CancellationToken>());
        vm.TotalSwipes.ShouldBe(1);
    }

    [Fact]
    public async Task Dislike_RecordsDislikedVote()
    {
        var repo = EmptyRepository();
        var vm = new SwipeViewModel(repo);

        await ((IAsyncRelayCommand)vm.DislikeCommand).ExecuteAsync(null);

        await repo.Received(1).AddVoteAsync(
            Arg.Is<SwipeVote>(v => !v.Liked),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public void CurrentSummary_ReflectsCurrentCountry()
    {
        var vm = new SwipeViewModel();
        vm.CurrentSummary.ShouldContain(vm.Current!.Name);
    }
}
