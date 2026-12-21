using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Services;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public class DataExchangeServiceTests
{
    private static DbContextOptions<AppDbContext> Options(string databaseName) =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

    [Fact]
    public async Task ExportThenImport_RoundTripsAllData()
    {
        var ct = TestContext.Current.CancellationToken;
        var source = Guid.NewGuid().ToString();
        var destination = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;

        await using (var context = new AppDbContext(Options(source)))
        {
            context.SwipeVotes.Add(new SwipeVote { UserId = "default", CountryCode = "FRA", Liked = true, VotedAt = now });
            context.SwipeVotes.Add(new SwipeVote { UserId = "default", CountryCode = "DEU", Liked = false, VotedAt = now.AddMinutes(1) });
            context.MatchVotes.Add(new MatchVote { UserId = "default", WinnerCode = "FRA", LoserCode = "DEU", VotedAt = now });
            context.GameStates.Add(new GameState { UserId = "default", CurrentScore = 5, HighScore = 9, BestStreak = 4 });
            await context.SaveChangesAsync(ct);
        }

        string json;
        await using (var context = new AppDbContext(Options(source)))
        {
            json = await new DataExchangeService(context).ExportAsync("default", ct);
        }

        await using (var context = new AppDbContext(Options(destination)))
        {
            var result = await new DataExchangeService(context).ImportAsync("default", json, ct);
            result.SwipeVotes.ShouldBe(2);
            result.MatchVotes.ShouldBe(1);
        }

        await using (var verify = new AppDbContext(Options(destination)))
        {
            (await verify.SwipeVotes.CountAsync(ct)).ShouldBe(2);
            (await verify.MatchVotes.CountAsync(ct)).ShouldBe(1);
            var state = await verify.GameStates.SingleAsync(ct);
            state.CurrentScore.ShouldBe(5);
            state.HighScore.ShouldBe(9);
            state.BestStreak.ShouldBe(4);
        }
    }

    [Fact]
    public async Task Import_ReplacesExistingData()
    {
        var ct = TestContext.Current.CancellationToken;
        var database = Guid.NewGuid().ToString();

        await using (var context = new AppDbContext(Options(database)))
        {
            context.SwipeVotes.Add(new SwipeVote { UserId = "default", CountryCode = "OLD", Liked = true });
            await context.SaveChangesAsync(ct);
        }

        const string json = """
        {
          "Version": 1,
          "UserId": "default",
          "SwipeVotes": [ { "CountryCode": "NEW", "Liked": false, "VotedAt": "2026-01-01T00:00:00Z" } ],
          "MatchVotes": []
        }
        """;

        await using (var context = new AppDbContext(Options(database)))
        {
            await new DataExchangeService(context).ImportAsync("default", json, ct);
        }

        await using (var verify = new AppDbContext(Options(database)))
        {
            var votes = await verify.SwipeVotes.ToListAsync(ct);
            votes.Count.ShouldBe(1);
            votes[0].CountryCode.ShouldBe("NEW");
        }
    }
}
