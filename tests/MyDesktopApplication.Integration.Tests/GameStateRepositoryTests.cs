using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Infrastructure.Repositories;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public sealed class GameStateRepositoryTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly GameStateRepository _repository;

    public GameStateRepositoryTests()
    {
        _repository = new GameStateRepository(_database);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task GetOrCreateAsync_CreatesNewState_WhenNoneExists()
    {
        var state = await _repository.GetOrCreateAsync("player-1", Ct);

        state.UserId.ShouldBe("player-1");
        state.CurrentScore.ShouldBe(0);
        state.TotalAnswered.ShouldBe(0);
    }

    [Fact]
    public async Task GetOrCreateAsync_ReturnsSameState_OnSecondCall()
    {
        var first = await _repository.GetOrCreateAsync("player-1", Ct);
        var second = await _repository.GetOrCreateAsync("player-1", Ct);

        second.Id.ShouldBe(first.Id);
    }

    [Fact]
    public async Task SaveAsync_PersistsScoreAndQuestionType()
    {
        var state = await _repository.GetOrCreateAsync("player-1", Ct);
        state.RecordAnswer(isCorrect: true);
        state.SelectedQuestionType = QuestionType.LifeExpectancy;
        await _repository.SaveAsync(state, Ct);

        var reloaded = await _repository.GetOrCreateAsync("player-1", Ct);

        reloaded.CurrentScore.ShouldBe(1);
        reloaded.TotalCorrect.ShouldBe(1);
        reloaded.TotalAnswered.ShouldBe(1);
        reloaded.CurrentStreak.ShouldBe(1);
        reloaded.SelectedQuestionType.ShouldBe(QuestionType.LifeExpectancy);
    }

    [Fact]
    public async Task Reset_ClearsCurrentScore_ButKeepsRecords()
    {
        var state = await _repository.GetOrCreateAsync("player-1", Ct);
        state.RecordAnswer(isCorrect: true);
        state.RecordAnswer(isCorrect: true);
        state.Reset();
        await _repository.SaveAsync(state, Ct);

        var reloaded = await _repository.GetOrCreateAsync("player-1", Ct);

        reloaded.CurrentScore.ShouldBe(0);
        reloaded.CurrentStreak.ShouldBe(0);
        reloaded.HighScore.ShouldBe(2);
        reloaded.BestStreak.ShouldBe(2);
    }

    [Fact]
    public async Task Settings_AreOnByDefaultAndPersisted()
    {
        var repository = new AppSettingsRepository(_database);
        var settings = await repository.GetOrCreateAsync("player-1", Ct);
        settings.SoundEnabled.ShouldBeTrue();
        settings.CaptureContextEnabled.ShouldBeTrue();

        settings.SoundEnabled = false;
        settings.ReduceMotion = true;
        await repository.SaveAsync(settings, Ct);

        var reloaded = await repository.GetOrCreateAsync("player-1", Ct);
        reloaded.SoundEnabled.ShouldBeFalse();
        reloaded.ReduceMotion.ShouldBeTrue();
        reloaded.HapticsEnabled.ShouldBeTrue();
    }
}
