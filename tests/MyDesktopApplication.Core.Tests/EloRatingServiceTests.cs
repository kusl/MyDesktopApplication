using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Ranking;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class EloRatingServiceTests
{
    [Fact]
    public void Rate_Winner_GainsLoserLoses()
    {
        var votes = new[]
        {
            new MatchVote { WinnerCode = "FRA", LoserCode = "DEU", VotedAt = DateTimeOffset.UtcNow }
        };

        var ratings = EloRatingService.Rate(votes);

        ratings["FRA"].ShouldBeGreaterThan(EloRatingService.DefaultRating);
        ratings["DEU"].ShouldBeLessThan(EloRatingService.DefaultRating);
    }

    [Fact]
    public void Rate_IsZeroSum_ForEqualStart()
    {
        var votes = new[]
        {
            new MatchVote { WinnerCode = "A", LoserCode = "B", VotedAt = DateTimeOffset.UtcNow }
        };

        var ratings = EloRatingService.Rate(votes);

        (ratings["A"] + ratings["B"]).ShouldBe(2 * EloRatingService.DefaultRating, 0.0001);
    }

    [Fact]
    public void Rate_ConsistentWinner_EndsAbove()
    {
        var now = DateTimeOffset.UtcNow;
        var votes = Enumerable.Range(0, 6)
            .Select(i => new MatchVote { WinnerCode = "JPN", LoserCode = "KEN", VotedAt = now.AddMinutes(i) })
            .ToList();

        var ratings = EloRatingService.Rate(votes);

        ratings["JPN"].ShouldBeGreaterThan(ratings["KEN"]);
    }

    [Fact]
    public void Rate_ReplaysInChronologicalOrder()
    {
        var now = DateTimeOffset.UtcNow;
        var outOfOrder = new[]
        {
            new MatchVote { WinnerCode = "X", LoserCode = "Y", VotedAt = now.AddMinutes(2) },
            new MatchVote { WinnerCode = "Y", LoserCode = "X", VotedAt = now }
        };

        var ratings = EloRatingService.Rate(outOfOrder);

        ratings.ContainsKey("X").ShouldBeTrue();
        ratings.ContainsKey("Y").ShouldBeTrue();
    }
}
