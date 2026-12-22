using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.Services;
using MyDesktopApplication.Shared.ViewModels;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class CountryQuizViewModelTests
{
    private readonly IActionRecorder _recorder = Substitute.For<IActionRecorder>();
    private readonly IFeedbackService _feedback = Substitute.For<IFeedbackService>();

    [Fact]
    public void NewViewModel_HasAQuestionAndNoScore()
    {
        var vm = new CountryQuizViewModel();

        vm.Country1.ShouldNotBeNull();
        vm.Country2.ShouldNotBeNull();
        vm.QuestionText.ShouldNotBeNullOrWhiteSpace();
        vm.SelectedQuestionType.ShouldBe(QuestionType.Population);
        vm.HasAnswered.ShouldBeFalse();
        vm.CurrentScore.ShouldBe(0);
        vm.HighScore.ShouldBe(0);
        vm.CurrentStreak.ShouldBe(0);
        vm.BestStreak.ShouldBe(0);
        vm.ScoreText.ShouldBe("0/0");
    }

    [Fact]
    public void Options_CoverEveryQuestionTypeAndMarkTheCurrentOne()
    {
        var vm = new CountryQuizViewModel();

        vm.Options.Count.ShouldBe(8);
        vm.Options.Single(option => option.IsSelected).Type.ShouldBe(QuestionType.Population);

        vm.Options.Single(option => option.Type == QuestionType.Gdp).IsSelected = true;

        vm.SelectedQuestionType.ShouldBe(QuestionType.Gdp);
        vm.Options.Single(option => option.IsSelected).Type.ShouldBe(QuestionType.Gdp);
    }

    [Fact]
    public void EveryQuestion_HasTwoCountriesWithDifferentValues()
    {
        var vm = new CountryQuizViewModel();

        foreach (var type in vm.QuestionTypes)
        {
            vm.SelectedQuestionType = type;
            for (var i = 0; i < 200; i++)
            {
                vm.NextRoundCommand.Execute(null);
                type.FormatValue(type.GetValue(vm.Country1!)).ShouldNotBe(type.FormatValue(type.GetValue(vm.Country2!)));
            }
        }
    }

    [Fact]
    public void CorrectAnswer_ScoresCelebratesAndIsRecorded()
    {
        var vm = Create();
        Celebration? celebration = null;
        vm.Celebrated += (_, e) => celebration = e;

        Answer(vm, correct: true);

        vm.HasAnswered.ShouldBeTrue();
        vm.IsCorrectAnswer.ShouldBeTrue();
        vm.CurrentScore.ShouldBe(1);
        vm.CurrentStreak.ShouldBe(1);
        vm.ScoreText.ShouldBe("1/1");
        vm.AccuracyText.ShouldBe("100%");
        vm.Country1Facts.Count.ShouldBe(8);
        celebration.ShouldNotBeNull();
        _feedback.Received(1).Play(FeedbackCue.Correct, FeedbackChannels.Sound | FeedbackChannels.Haptics);
        _recorder.Received(1).Record(
            Arg.Is<QuizAnswer>(answer => answer.IsCorrect
                && answer.SelectedCode == answer.CorrectCode
                && answer.Country1Code == vm.Country1!.Code
                && answer.Country2Code == vm.Country2!.Code),
            Arg.Any<GameState>());
    }

    [Fact]
    public void WrongAnswer_EndsTheStreakAndMarksBothCards()
    {
        var vm = Create();
        Answer(vm, correct: true);
        vm.NextRoundCommand.Execute(null);

        Answer(vm, correct: false);

        vm.IsWrongAnswer.ShouldBeTrue();
        vm.CurrentStreak.ShouldBe(0);
        vm.BestStreak.ShouldBe(1);
        vm.ScoreText.ShouldBe("1/2");
        (vm.IsCountry1Wrong ^ vm.IsCountry2Wrong).ShouldBeTrue();
        (vm.IsCountry1Correct ^ vm.IsCountry2Correct).ShouldBeTrue();
        _feedback.Received(1).Play(FeedbackCue.Incorrect, Arg.Any<FeedbackChannels>());
        _recorder.Received(1).Record(
            Arg.Is<QuizAnswer>(answer => !answer.IsCorrect && answer.SelectedCode != answer.CorrectCode),
            Arg.Any<GameState>());
    }

    [Fact]
    public void SecondAnswer_ToTheSameQuestion_IsIgnored()
    {
        var vm = Create();
        Answer(vm, correct: true);

        Answer(vm, correct: false);

        vm.ScoreText.ShouldBe("1/1");
        _recorder.Received(1).Record(Arg.Any<QuizAnswer>(), Arg.Any<GameState>());
    }

    [Fact]
    public void ThirdCorrectAnswerInARow_IsAMilestone()
    {
        var vm = Create();
        List<Celebration> celebrations = [];
        vm.Celebrated += (_, e) => celebrations.Add(e);

        for (var i = 0; i < 3; i++)
        {
            Answer(vm, correct: true);
            vm.NextRoundCommand.Execute(null);
        }

        celebrations.Count.ShouldBe(3);
        celebrations[2].Message.ShouldBe("3 in a row!");
        celebrations[2].Intensity.ShouldBeGreaterThan(celebrations[0].Intensity);
        _feedback.Received(1).Play(FeedbackCue.Milestone, Arg.Any<FeedbackChannels>());
    }

    [Fact]
    public void NewGame_AsksFirst_AndKeepsTheRecords()
    {
        var vm = Create();
        Answer(vm, correct: true);

        vm.RequestResetGameCommand.Execute(null);
        vm.IsResetConfirmationVisible.ShouldBeTrue();
        vm.CurrentScore.ShouldBe(1);
        vm.ConfirmResetGameCommand.Execute(null);

        vm.IsResetConfirmationVisible.ShouldBeFalse();
        vm.CurrentScore.ShouldBe(0);
        vm.HighScore.ShouldBe(1);
        vm.BestStreak.ShouldBe(1);
        _recorder.Received(1).Save(Arg.Is<GameState>(state => state.CurrentScore == 0));
    }

    [Fact]
    public async Task QuestionType_IsRestoredWithoutSavingAgain()
    {
        var saved = new GameState { SelectedQuestionType = QuestionType.Hdi, CurrentScore = 4, HighScore = 6 };
        var vm = new CountryQuizViewModel(Fakes.Game(saved), _recorder);

        await vm.InitializeAsync();

        vm.SelectedQuestionType.ShouldBe(QuestionType.Hdi);
        vm.CurrentScore.ShouldBe(4);
        vm.HighScore.ShouldBe(6);
        _recorder.DidNotReceive().Save(Arg.Any<GameState>());
    }

    [Fact]
    public void QuestionType_IsSavedWhenChanged()
    {
        var vm = Create();

        vm.SelectedQuestionType = QuestionType.Area;

        _recorder.Received(1).Save(Arg.Is<GameState>(state => state.SelectedQuestionType == QuestionType.Area));
    }

    private CountryQuizViewModel Create()
    {
        var preferences = new AppPreferences();
        return new CountryQuizViewModel(
            null,
            _recorder,
            preferences: preferences,
            feedback: new FeedbackPlayer(preferences, _feedback));
    }

    private static void Answer(CountryQuizViewModel vm, bool correct)
    {
        var type = vm.SelectedQuestionType;
        var isFirstHigher = type.GetValue(vm.Country1!) > type.GetValue(vm.Country2!);
        vm.SelectCountryCommand.Execute(isFirstHigher == correct ? "1" : "2");
    }
}
