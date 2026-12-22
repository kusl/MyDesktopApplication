using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Serialization;
using MyDesktopApplication.Infrastructure.Repositories;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public sealed class EventRepositoryTests : IDisposable
{
    private readonly TestDatabase _database = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task Swipes_AreReadInTheOrderTheyHappened()
    {
        var repository = new SwipeVoteRepository(_database);
        await repository.AddAsync(SampleHistory.Swipe("B", liked: true, second: 5), Ct);
        await repository.AddAsync(SampleHistory.Swipe("A", liked: false), Ct);

        var votes = await repository.GetForUserAsync("default", Ct);

        votes.Select(vote => vote.CountryCode).ShouldBe(["A", "B"]);
        votes[0].Liked.ShouldBeFalse();
        votes[0].VotedAt.ShouldBe(SampleHistory.Start);
    }

    [Fact]
    public async Task Matches_KeepWinnerAndLoser()
    {
        var repository = new MatchVoteRepository(_database);
        await repository.AddAsync(SampleHistory.Match("FRA", "DEU"), Ct);

        var vote = (await repository.GetForUserAsync("default", Ct)).Single();

        vote.WinnerCode.ShouldBe("FRA");
        vote.LoserCode.ShouldBe("DEU");
    }

    [Fact]
    public async Task Users_AreKeptApart()
    {
        var repository = new SwipeVoteRepository(_database);
        await repository.AddAsync(SampleHistory.Swipe("A", liked: true), Ct);
        await repository.AddAsync(new SwipeVote { UserId = "other", CountryCode = "B" }, Ct);

        (await repository.CountAsync("default", Ct)).ShouldBe(1);
        (await repository.GetForUserAsync("other", Ct)).Single().CountryCode.ShouldBe("B");
    }

    [Fact]
    public async Task Context_IsStoredWithTheRecord()
    {
        var repository = new SwipeVoteRepository(_database);
        var vote = SampleHistory.Swipe("FRA", liked: true);
        vote.Context = SampleHistory.Context();
        await repository.AddAsync(vote, Ct);

        var stored = (await repository.GetForUserAsync("default", Ct)).Single();

        stored.Context.ShouldNotBeNull();
        HistoryJson.SerializeContext(stored.Context).ShouldBe(HistoryJson.SerializeContext(vote.Context));
        stored.Context.Sensors.Count.ShouldBe(10);
        stored.Context.Sensors[6].Status.ShouldBe(CaptureStatus.Unavailable);
    }

    [Fact]
    public async Task Answers_AreSavedTogetherWithTheScore()
    {
        var progress = new GameState();
        progress.RecordAnswer(true);

        await new QuizAnswerRepository(_database).AddAsync(SampleHistory.Answer(isCorrect: true), progress, Ct);

        var answer = (await new QuizAnswerRepository(_database).GetForUserAsync("default", Ct)).Single();
        answer.QuestionType.ShouldBe(QuestionType.Gdp);
        answer.CorrectCode.ShouldBe("DEU");
        var state = await new GameStateRepository(_database).GetOrCreateAsync("default", Ct);
        state.TotalAnswered.ShouldBe(1);
        state.CurrentScore.ShouldBe(1);
    }

    [Fact]
    public async Task EveryStoredTimestamp_IsUtcWithTrailingZ()
    {
        await SampleHistory.AddAsync(_database, Ct);

        var stored = _database.ReadColumn(
            """
            SELECT "VotedAt" FROM "SwipeVotes" UNION ALL SELECT "CreatedAt" FROM "SwipeVotes"
            UNION ALL SELECT "VotedAt" FROM "MatchVotes" UNION ALL SELECT "AnsweredAt" FROM "QuizAnswers"
            UNION ALL SELECT "UpdatedAt" FROM "GameStates"
            """);

        stored.Count.ShouldBe(9);
        stored.ShouldAllBe(value => value.Length == 28 && value.EndsWith('Z') && value[10] == 'T');
        stored.ShouldContain("2026-03-04T05:06:07.0000000Z");
    }
}
