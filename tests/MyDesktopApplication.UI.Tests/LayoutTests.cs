using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.VisualTree;
using MyDesktopApplication.Shared.Controls;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;
using MyDesktopApplication.Shared.Views;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

[Collection(HeadlessCollection.Name)]
public sealed class LayoutTests
{
    private const double Tolerance = 0.6;
    private const double PageMargins = 40;
    private const double MaxRanksWidth = 760;
    private const double ScrollBarAllowance = 20;

    private readonly HeadlessFixture _headless;

    public LayoutTests(HeadlessFixture headless) => _headless = headless;

    [Theory]
    [InlineData(360.0)]
    [InlineData(430.0)]
    [InlineData(1200.0)]
    public async Task RanksRows_AreAllEquallyWideAndFillTheList(double width)
    {
        var viewModel = await CreateRanksAsync();

        await _headless.RunAsync(() =>
        {
            var view = new RanksView { DataContext = viewModel };
            HeadlessFixture.Show(view, width, 1000);

            var list = view.FindControl<ItemsControl>("SwipeList").ShouldNotBeNull();
            var rows = GetRows(list);

            rows.Count.ShouldBe(4);
            rows.ShouldAllBe(row => Math.Abs(row.Bounds.Width - list.Bounds.Width) < Tolerance);
            list.Bounds.Width.ShouldBeGreaterThan(Math.Min(width - PageMargins, MaxRanksWidth) - ScrollBarAllowance);
        });
    }

    [Fact]
    public async Task RanksRows_KeepTheirWidth_WhenOneIsExpanded()
    {
        var viewModel = await CreateRanksAsync();

        await _headless.RunAsync(() =>
        {
            var view = new RanksView { DataContext = viewModel };
            var window = HeadlessFixture.Show(view, 430, 1400);
            var list = view.FindControl<ItemsControl>("SwipeList").ShouldNotBeNull();
            var before = GetRows(list)[0].Bounds;

            viewModel.SwipeRows[0].ToggleCommand.Execute(null);
            window.UpdateLayout();

            var rows = GetRows(list);
            rows[0].Bounds.Width.ShouldBe(before.Width, Tolerance);
            rows[0].Bounds.Height.ShouldBeGreaterThan(before.Height + 100);
            rows[1].Bounds.Height.ShouldBe(before.Height, Tolerance);
        });
    }

    [Fact]
    public Task QuizTopics_AreChipsWithoutAnIndicatorLine() => _headless.RunAsync(() =>
    {
        var view = new QuizView { DataContext = new CountryQuizViewModel() };
        var window = HeadlessFixture.Show(view, 360, 900);

        var chips = view.GetVisualDescendants().OfType<RadioButton>().ToList();

        chips.Count.ShouldBe(8);
        chips.Count(chip => chip.IsChecked == true).ShouldBe(1);
        view.GetVisualDescendants().OfType<ListBox>().ShouldBeEmpty();
        foreach (var chip in chips)
        {
            chip.GetVisualDescendants().OfType<Shape>().ShouldBeEmpty();
            chip.CornerRadius.TopLeft.ShouldBe(chip.Bounds.Height / 2, Tolerance);
            GetBounds(chip, window).Right.ShouldBeLessThanOrEqualTo(360);
        }
    });

    [Fact]
    public Task QuizTopic_CanBeChosenWithAChip() => _headless.RunAsync(() =>
    {
        var viewModel = new CountryQuizViewModel();
        var view = new QuizView { DataContext = viewModel };
        HeadlessFixture.Show(view, 360, 900);
        var chips = view.GetVisualDescendants().OfType<RadioButton>().ToList();

        chips[3].IsChecked = true;

        viewModel.SelectedQuestionType.ShouldBe(viewModel.QuestionTypes[3]);
        chips.Count(chip => chip.IsChecked == true).ShouldBe(1);
    });

    [Theory]
    [InlineData(360.0, false)]
    [InlineData(1200.0, true)]
    public Task MatchCards_ShareTheScreenEqually(double width, bool sideBySide) => _headless.RunAsync(() =>
    {
        var view = new MatchView { DataContext = new MatchViewModel() };
        var window = HeadlessFixture.Show(view, width, 800);

        var left = GetBounds(view.FindControl<Button>("LeftCard").ShouldNotBeNull(), window);
        var right = GetBounds(view.FindControl<Button>("RightCard").ShouldNotBeNull(), window);

        right.Width.ShouldBe(left.Width, Tolerance);
        right.Height.ShouldBe(left.Height, Tolerance);
        left.Height.ShouldBeGreaterThan(sideBySide ? 550 : 280);
        if (sideBySide)
            right.X.ShouldBeGreaterThan(left.Right);
        else
            right.Y.ShouldBeGreaterThan(left.Bottom);
    });

    [Theory]
    [InlineData(500.0, 0.0, 214.0)]
    [InlineData(800.0, 407.0, 0.0)]
    public Task VersusPanel_PlacesTheSecondCard(double width, double x, double y) => _headless.RunAsync(() =>
    {
        var second = new Border();
        var badge = new Border { Width = 40, Height = 40 };
        var panel = new VersusPanel { Children = { new Border(), second, badge } };
        var size = new Size(width, 414);

        panel.Measure(size);
        panel.Arrange(new Rect(size));

        second.Bounds.X.ShouldBe(x, Tolerance);
        second.Bounds.Y.ShouldBe(y, Tolerance);
        badge.Bounds.Center.X.ShouldBe(width / 2, Tolerance);
        badge.Bounds.Center.Y.ShouldBe(207, Tolerance);
    });

    [Theory]
    [InlineData(360.0, 640.0)]
    [InlineData(1280.0, 800.0)]
    public Task EveryPage_FitsPhonesAndDesktops(double width, double height) => _headless.RunAsync(async () =>
    {
        var shell = new ShellViewModel();
        var view = new ShellView { DataContext = shell };
        var window = HeadlessFixture.Show(view, width, height);

        foreach (var (tab, type) in new (string, Type)[]
        {
            ("Swipe", typeof(SwipeView)),
            ("Match", typeof(MatchView)),
            ("Ranks", typeof(RanksView)),
            ("Settings", typeof(SettingsView)),
            ("Quiz", typeof(QuizView))
        })
        {
            await shell.NavigateCommand.ExecuteAsync(tab);
            window.UpdateLayout();

            var page = view.GetVisualDescendants().OfType<UserControl>().Last(control => control.GetType() == type);
            page.Bounds.Width.ShouldBe(width, Tolerance);
            var buttons = page.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible);
            buttons.ShouldAllBe(button => GetBounds(button, window).Right <= width + Tolerance);
        }
    });

    private static async Task<RanksViewModel> CreateRanksAsync()
    {
        var viewModel = new RanksViewModel(
            Fakes.Swipes(
                Fakes.Swipe("ATG", true),
                Fakes.Swipe("BIH", true),
                Fakes.Swipe("FRA", false),
                Fakes.Swipe("JPN", true)),
            Fakes.Matches(),
            preferences: new AppPreferences { ReduceMotion = true });
        await viewModel.RefreshAsync();
        return viewModel;
    }

    private static List<Border> GetRows(ItemsControl list)
        => [.. list.GetVisualDescendants().OfType<Border>()
            .Where(border => border.Classes.Contains("leaderboardRow"))
            .OrderBy(border => GetBounds(border, list).Y)];

    private static Rect GetBounds(Visual visual, Visual relativeTo)
        => new Rect(visual.Bounds.Size).TransformToAABB(visual.TransformToVisual(relativeTo) ?? Matrix.Identity);
}
