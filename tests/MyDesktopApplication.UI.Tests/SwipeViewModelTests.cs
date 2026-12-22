using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class SwipeViewModelTests
{
    private readonly IActionRecorder _recorder = Substitute.For<IActionRecorder>();

    [Fact]
    public void NewViewModel_DealsTwoDifferentCountries()
    {
        var vm = new SwipeViewModel();

        vm.Current.ShouldNotBeNull();
        vm.Next.ShouldNotBeNull();
        vm.Next.Code.ShouldNotBe(vm.Current.Code);
        vm.CurrentSummary.ShouldContain(vm.Current.Name);
    }

    [Fact]
    public void Like_RecordsTheVote_AndBringsUpTheNextCard()
    {
        var vm = new SwipeViewModel(null, _recorder);
        var first = vm.Current!;
        var second = vm.Next!;

        vm.LikeCommand.Execute(null);

        _recorder.Received(1).Record(Arg.Is<SwipeVote>(vote => vote.CountryCode == first.Code && vote.Liked));
        vm.Current.ShouldBe(second);
        vm.Next!.Code.ShouldNotBe(second.Code);
        vm.CountText.ShouldBe("1 swipe");
    }

    [Fact]
    public void Dislike_RecordsTheVote()
    {
        var vm = new SwipeViewModel(null, _recorder);

        vm.DislikeCommand.Execute(null);

        _recorder.Received(1).Record(Arg.Is<SwipeVote>(vote => !vote.Liked));
    }

    [Fact]
    public async Task Initialize_CountsEarlierSwipes()
    {
        var vm = new SwipeViewModel(Fakes.Swipes(Fakes.Swipe("FRA", true), Fakes.Swipe("DEU", false)));

        await vm.InitializeAsync();

        vm.TotalSwipes.ShouldBe(2);
        vm.CountText.ShouldBe("2 swipes");
    }

    [Theory]
    [InlineData(true, true, FeedbackChannels.Sound | FeedbackChannels.Haptics)]
    [InlineData(true, false, FeedbackChannels.Sound)]
    [InlineData(false, true, FeedbackChannels.Haptics)]
    public void Like_UsesOnlyTheChannelsTurnedOn(bool sound, bool haptics, FeedbackChannels expected)
    {
        var service = Substitute.For<IFeedbackService>();
        var preferences = new AppPreferences { SoundEnabled = sound, HapticsEnabled = haptics };
        var vm = new SwipeViewModel(null, feedback: new FeedbackPlayer(preferences, service));

        vm.LikeCommand.Execute(null);

        service.Received(1).Play(FeedbackCue.Like, expected);
    }

    [Fact]
    public void Like_IsSilent_WhenEverythingIsOff()
    {
        var service = Substitute.For<IFeedbackService>();
        var preferences = new AppPreferences { SoundEnabled = false, HapticsEnabled = false };
        var vm = new SwipeViewModel(null, feedback: new FeedbackPlayer(preferences, service));

        vm.LikeCommand.Execute(null);

        service.DidNotReceive().Play(Arg.Any<FeedbackCue>(), Arg.Any<FeedbackChannels>());
    }
}
