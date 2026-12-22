using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Identity;
using MyDesktopApplication.Infrastructure.Repositories;
using MyDesktopApplication.Infrastructure.Services;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public sealed class SchemaUpgradeTests : IDisposable
{
    private readonly TestDatabase _database = FirstVersionDatabase.Create();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Upgrade_KeepsRecordsAndFixesIdsAndTimestamps()
    {
        _database.Initialize();

        var votes = await new SwipeVoteRepository(_database).GetForUserAsync("default", Ct);
        votes.Select(vote => vote.CountryCode).ShouldBe(["FRA", "DEU"]);
        votes.ShouldAllBe(vote => Uuid7.IsValid(vote.Id));
        _database.ReadColumn("""SELECT "VotedAt" FROM "SwipeVotes" ORDER BY "VotedAt" """)
            .ShouldBe(["2026-03-04T05:06:07.1234567Z", "2026-03-04T05:06:08.0000000Z"]);
        _database.ReadColumn("SELECT CAST(user_version AS TEXT) FROM pragma_user_version").ShouldBe(["2"]);
    }

    [Fact]
    public async Task Upgrade_KeepsScoresFromBeforeAnswersWereStored()
    {
        _database.Initialize();

        var state = await new GameStateRepository(_database).GetOrCreateAsync("default", Ct);
        state.TotalAnswered.ShouldBe(40);
        state.LegacyAnswered.ShouldBe(40);
        state.LegacyCorrect.ShouldBe(30);
        state.HighScore.ShouldBe(8);
        state.SelectedQuestionType.ShouldBe(QuestionType.Hdi);
    }

    [Fact]
    public async Task Upgrade_Twice_ChangesNothingMore()
    {
        _database.Initialize();
        var first = await new SwipeVoteRepository(_database).GetForUserAsync("default", Ct);

        _database.Initialize();

        var second = await new SwipeVoteRepository(_database).GetForUserAsync("default", Ct);
        second.Select(vote => vote.Id).ShouldBe(first.Select(vote => vote.Id));
    }

    [Fact]
    public async Task UpgradedDatabase_AcceptsNewRecords()
    {
        _database.Initialize();

        await SampleHistory.AddAsync(_database, Ct);

        (await new QuizAnswerRepository(_database).CountAsync("default", Ct)).ShouldBe(3);
        (await new SwipeVoteRepository(_database).CountAsync("default", Ct)).ShouldBe(4);
    }

    [Fact]
    public async Task OldJsonExport_MatchesTheUpgradedRecords()
    {
        _database.Initialize();

        var outcome = await new DataExchangeService(_database)
            .ImportAsync("default", FirstVersionDatabase.MatchingJsonExport, Ct);

        var total = outcome.ShouldBeImported().Total;
        total.Added.ShouldBe(0);
        total.Skipped.ShouldBe(3);
    }
}
