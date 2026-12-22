using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Identity;
using MyDesktopApplication.Infrastructure.Repositories;
using MyDesktopApplication.Infrastructure.Services;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public sealed partial class DataExchangeServiceTests : IDisposable
{
    private const string FirstFormat =
        """
        {
          "Version": 1,
          "ExportedAt": "2026-01-02T03:04:05.678Z",
          "UserId": "default",
          "GameState": {
            "CurrentScore": 5, "HighScore": 9, "CurrentStreak": 2, "BestStreak": 4,
            "TotalCorrect": 12, "TotalAnswered": 20, "SelectedQuestionType": null
          },
          "SwipeVotes": [ { "CountryCode": "JPN", "Liked": true, "VotedAt": "2026-01-01T00:00:00Z" } ],
          "MatchVotes": [ { "WinnerCode": "JPN", "LoserCode": "KEN", "VotedAt": "2026-01-01T00:00:01Z" } ]
        }
        """;

    private readonly TestDatabase _source = new();
    private readonly TestDatabase _destination = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _source.Dispose();
        _destination.Dispose();
    }

    [Fact]
    public async Task ExportThenImport_KeepsEveryRecordAndItsContext()
    {
        await SampleHistory.AddAsync(_source, Ct);

        var json = await new DataExchangeService(_source).ExportAsync("default", Ct);
        var summary = (await new DataExchangeService(_destination).ImportAsync("default", json, Ct)).ShouldBeImported();

        summary.SwipeVotes.Added.ShouldBe(2);
        summary.MatchVotes.Added.ShouldBe(1);
        summary.QuizAnswers.Added.ShouldBe(3);

        var before = await new SwipeVoteRepository(_source).GetForUserAsync("default", Ct);
        var after = await new SwipeVoteRepository(_destination).GetForUserAsync("default", Ct);
        after.Select(vote => vote.Id).ShouldBe(before.Select(vote => vote.Id));
        after[0].Context!.Location.Latitude.ShouldBe(40.7128);
        after[0].Context!.Id.ShouldBe(before[0].Context!.Id);

        var state = await new GameStateRepository(_destination).GetOrCreateAsync("default", Ct);
        state.TotalAnswered.ShouldBe(3);
        state.TotalCorrect.ShouldBe(2);
        state.CurrentScore.ShouldBe(2);
        state.BestStreak.ShouldBe(2);
    }

    [Fact]
    public async Task Import_Twice_AddsNothingTheSecondTime()
    {
        await SampleHistory.AddAsync(_source, Ct);
        var json = await new DataExchangeService(_source).ExportAsync("default", Ct);
        var destination = new DataExchangeService(_destination);
        await destination.ImportAsync("default", json, Ct);

        var second = (await destination.ImportAsync("default", json, Ct)).ShouldBeImported();

        second.Total.Added.ShouldBe(0);
        second.Total.Skipped.ShouldBe(6);
        (await CountAsync(_destination)).ShouldBe(6);
    }

    [Fact]
    public async Task Import_KeepsWhatWasAlreadyHere()
    {
        await SampleHistory.AddAsync(_source, Ct);
        var json = await new DataExchangeService(_source).ExportAsync("default", Ct);
        await new SwipeVoteRepository(_destination).AddAsync(SampleHistory.Swipe("BRA", liked: true), Ct);

        await new DataExchangeService(_destination).ImportAsync("default", json, Ct);

        var votes = await new SwipeVoteRepository(_destination).GetForUserAsync("default", Ct);
        votes.Select(vote => vote.CountryCode).ShouldBe(["BRA", "FRA", "DEU"], ignoreOrder: true);
    }

    [Fact]
    public async Task Export_UsesVersion7IdsAndUtcTimestampsEverywhere()
    {
        await SampleHistory.AddAsync(_source, Ct);

        var json = await new DataExchangeService(_source).ExportAsync("default", Ct);

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        root.GetProperty("formatVersion").GetInt32().ShouldBe(2);
        root.GetProperty("settings").GetProperty("soundEnabled").GetBoolean().ShouldBeTrue();
        foreach (var list in new[] { "quizAnswers", "swipeVotes", "matchVotes" })
        {
            foreach (var record in root.GetProperty(list).EnumerateArray())
            {
                Uuid7.IsValid(record.GetProperty("id").GetGuid()).ShouldBeTrue();
                record.GetProperty("context").GetProperty("sensors").GetArrayLength().ShouldBe(10);
            }
        }

        var timestamps = Timestamps().Matches(json).Select(match => match.Value).ToList();
        timestamps.Count.ShouldBeGreaterThan(20);
        timestamps.ShouldAllBe(value => value.EndsWith("Z\""));
    }

    [Fact]
    public async Task FirstFormat_CanStillBeImported_Once()
    {
        var service = new DataExchangeService(_destination);

        var first = (await service.ImportAsync("default", FirstFormat, Ct)).ShouldBeImported();
        var second = (await service.ImportAsync("default", FirstFormat, Ct)).ShouldBeImported();

        first.Total.Added.ShouldBe(2);
        second.Total.Added.ShouldBe(0);
        var state = await new GameStateRepository(_destination).GetOrCreateAsync("default", Ct);
        state.TotalAnswered.ShouldBe(20);
        state.TotalCorrect.ShouldBe(12);
        state.HighScore.ShouldBe(9);
        state.CurrentScore.ShouldBe(5);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("null")]
    [InlineData("""{ "formatVersion": 99 }""")]
    [InlineData("""{ "formatVersion": 2, "swipeVotes": [ { "countryCode": "FRA", "liked": true, "votedAt": "2026-01-01T00:00:00Z" } ] }""")]
    [InlineData("""{ "formatVersion": 2, "swipeVotes": [ { "id": "7c9e6679-7425-40de-944b-e07fc1f90ae7", "countryCode": "FRA", "liked": true, "votedAt": "2026-01-01T00:00:00Z" } ] }""")]
    [InlineData("""{ "formatVersion": 2, "matchVotes": [ { "id": "019b0000-0000-7000-8000-000000000001", "winnerCode": "FRA", "votedAt": "2026-01-01T00:00:00Z" } ] }""")]
    [InlineData("""{ "formatVersion": 2, "swipeVotes": [ { "id": "019b0000-0000-7000-8000-000000000001", "countryCode": "FRA", "liked": true, "votedAt": "yesterday" } ] }""")]
    [InlineData("""{ "formatVersion": 2, "gameState": { "highScore": -4 } }""")]
    public async Task DamagedFiles_AreRejectedWithoutChangingAnything(string json)
    {
        await SampleHistory.AddAsync(_destination, Ct);

        var outcome = await new DataExchangeService(_destination).ImportAsync("default", json, Ct);

        outcome.ShouldBeRejected().Reason.ShouldNotBeNullOrWhiteSpace();
        (await CountAsync(_destination)).ShouldBe(6);
    }

    private static async Task<int> CountAsync(TestDatabase database)
    {
        await using var context = database.CreateDbContext();
        return await context.SwipeVotes.CountAsync(Ct)
            + await context.MatchVotes.CountAsync(Ct)
            + await context.QuizAnswers.CountAsync(Ct);
    }

    [GeneratedRegex("\"\\d{4}-\\d{2}-\\d{2}T[^\"]*\"")]
    private static partial Regex Timestamps();
}
