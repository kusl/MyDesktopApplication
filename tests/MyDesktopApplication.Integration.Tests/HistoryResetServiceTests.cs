using MyDesktopApplication.Infrastructure.Repositories;
using MyDesktopApplication.Infrastructure.Services;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public sealed class HistoryResetServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task DeleteAll_RemovesHistoryAndScores_ButKeepsSettings()
    {
        await SampleHistory.AddAsync(_database, Ct);
        var settings = new AppSettingsRepository(_database);
        var saved = await settings.GetOrCreateAsync("default", Ct);
        saved.SoundEnabled = false;
        await settings.SaveAsync(saved, Ct);

        var deleted = await new HistoryResetService(_database).DeleteAllAsync("default", Ct);

        deleted.ShouldBe(6);
        (await new SwipeVoteRepository(_database).CountAsync("default", Ct)).ShouldBe(0);
        (await new MatchVoteRepository(_database).CountAsync("default", Ct)).ShouldBe(0);
        (await new QuizAnswerRepository(_database).CountAsync("default", Ct)).ShouldBe(0);
        var state = await new GameStateRepository(_database).GetOrCreateAsync("default", Ct);
        state.HighScore.ShouldBe(0);
        state.TotalAnswered.ShouldBe(0);
        (await settings.GetOrCreateAsync("default", Ct)).SoundEnabled.ShouldBeFalse();
    }
}
