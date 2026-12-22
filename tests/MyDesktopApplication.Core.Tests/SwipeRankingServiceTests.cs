using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Ranking;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class SwipeRankingServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 15, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Rank_LikedCountry_RanksAboveDisliked()
    {
        var votes = new[]
        {
            new SwipeVote { CountryCode = "FRA", Liked = true, VotedAt = Now },
            new SwipeVote { CountryCode = "DEU", Liked = false, VotedAt = Now }
        };

        var ranked = SwipeRankingService.Rank(votes, Now);

        ranked[0].CountryCode.ShouldBe("FRA");
        ranked[^1].CountryCode.ShouldBe("DEU");
    }

    [Fact]
    public void Rank_RecentDislike_OutweighsOldLike()
    {
        var votes = new[]
        {
            new SwipeVote { CountryCode = "MLI", Liked = true, VotedAt = Now.AddDays(-14) },
            new SwipeVote { CountryCode = "MLI", Liked = false, VotedAt = Now }
        };

        var mali = SwipeRankingService.Rank(votes, Now).Single(r => r.CountryCode == "MLI");

        mali.Score.ShouldBeLessThan(0);
        mali.Likes.ShouldBe(1);
        mali.Dislikes.ShouldBe(1);
    }

    [Fact]
    public void Rank_CountsLikesAndDislikes()
    {
        var votes = new[]
        {
            new SwipeVote { CountryCode = "JPN", Liked = true, VotedAt = Now },
            new SwipeVote { CountryCode = "JPN", Liked = true, VotedAt = Now },
            new SwipeVote { CountryCode = "JPN", Liked = false, VotedAt = Now }
        };

        var japan = SwipeRankingService.Rank(votes, Now).Single();

        japan.Likes.ShouldBe(2);
        japan.Dislikes.ShouldBe(1);
        japan.Score.ShouldBeGreaterThan(0);
    }

    [Fact]
    public void Rank_FutureVote_DoesNotThrowAndIsWeightedFully()
    {
        var votes = new[]
        {
            new SwipeVote { CountryCode = "BRA", Liked = true, VotedAt = Now.AddDays(1) }
        };

        var brazil = SwipeRankingService.Rank(votes, Now).Single();

        brazil.Score.ShouldBe(1.0, 0.0001);
    }
}
