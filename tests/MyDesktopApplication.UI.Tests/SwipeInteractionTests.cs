using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Controls;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;
using MyDesktopApplication.Shared.Views;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

[Collection(HeadlessCollection.Name)]
public sealed class SwipeInteractionTests
{
    private readonly HeadlessFixture _headless;
    private readonly IActionRecorder _recorder = Substitute.For<IActionRecorder>();

    public SwipeInteractionTests(HeadlessFixture headless) => _headless = headless;

    [Theory]
    [InlineData("LikeButton", true, false)]
    [InlineData("NopeButton", false, false)]
    [InlineData("LikeButton", true, true)]
    public Task Buttons_ThrowTheCardAndRecordTheVote(string name, bool liked, bool reduceMotion) => _headless.RunAsync(async () =>
    {
        var (view, viewModel, _) = Show(reduceMotion);

        view.FindControl<Button>(name).ShouldNotBeNull().RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        (await HeadlessFixture.WaitUntilAsync(() => viewModel.TotalSwipes == 1)).ShouldBeTrue();
        _recorder.Received(1).Record(Arg.Is<SwipeVote>(vote => vote.Liked == liked));
    });

    [Fact]
    public Task ArrowKeys_WorkLikeTheButtons() => _headless.RunAsync(async () =>
    {
        var (_, viewModel, window) = Show(reduceMotion: false);

        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);

        (await HeadlessFixture.WaitUntilAsync(() => viewModel.TotalSwipes == 1)).ShouldBeTrue();
        _recorder.Received(1).Record(Arg.Is<SwipeVote>(vote => vote.Liked));
    });

    [Theory]
    [InlineData(180.0, true)]
    [InlineData(-180.0, false)]
    public Task LongDrag_RecordsTheVote(double distance, bool liked) => _headless.RunAsync(async () =>
    {
        var (view, viewModel, window) = Show(reduceMotion: false);

        Drag(view, window, distance);

        (await HeadlessFixture.WaitUntilAsync(() => viewModel.TotalSwipes == 1)).ShouldBeTrue();
        _recorder.Received(1).Record(Arg.Is<SwipeVote>(vote => vote.Liked == liked));
    });

    [Fact]
    public Task ShortDrag_SpringsBackWithoutAVote() => _headless.RunAsync(async () =>
    {
        var (view, viewModel, window) = Show(reduceMotion: false);
        var card = view.FindControl<SwipeCard>("Card").ShouldNotBeNull();

        Drag(view, window, 24);

        (await HeadlessFixture.WaitUntilAsync(() => card.Progress < 0.001)).ShouldBeTrue();
        viewModel.TotalSwipes.ShouldBe(0);
    });

    [Fact]
    public Task Drag_FadesInTheMatchingStamp() => _headless.RunAsync(() =>
    {
        var (view, _, window) = Show(reduceMotion: false);
        var card = view.FindControl<SwipeCard>("Card").ShouldNotBeNull();
        var center = GetCenter(card, window);

        window.MouseDown(center, MouseButton.Left);
        window.MouseMove(center + new Vector(SwipeCard.CommitDistance / 2, 0));

        card.LikeOpacity.ShouldBe(0.5, 0.05);
        card.NopeOpacity.ShouldBe(0);
    });

    private (SwipeView View, SwipeViewModel ViewModel, Window Window) Show(bool reduceMotion)
    {
        var preferences = new AppPreferences { ReduceMotion = reduceMotion };
        var viewModel = new SwipeViewModel(null, _recorder, preferences: preferences);
        var view = new SwipeView { DataContext = viewModel };
        return (view, viewModel, HeadlessFixture.Show(view, 400, 800));
    }

    private static void Drag(SwipeView view, Window window, double distance)
    {
        var center = GetCenter(view.FindControl<SwipeCard>("Card").ShouldNotBeNull(), window);
        window.MouseDown(center, MouseButton.Left);
        window.MouseMove(center + new Vector(distance / 2, 0));
        window.MouseMove(center + new Vector(distance, 0));
        window.MouseUp(center + new Vector(distance, 0), MouseButton.Left);
    }

    private static Point GetCenter(SwipeCard card, Window window)
        => card.TranslatePoint(new Rect(card.Bounds.Size).Center, window) ?? default;
}
