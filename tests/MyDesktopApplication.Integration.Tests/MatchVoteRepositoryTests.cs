using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Repositories;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public class MatchVoteRepositoryTests
{
    private static DbContextOptions<AppDbContext> Options(string databaseName) =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

    [Fact]
    public async Task AddVoteAsync_PersistsWinnerAndLoser()
    {
        await using var context = new AppDbContext(Options(Guid.NewGuid().ToString()));
        var repository = new MatchVoteRepository(context);

        await repository.AddVoteAsync(
            new MatchVote { UserId = "default", WinnerCode = "FRA", LoserCode = "DEU" },
            TestContext.Current.CancellationToken);

        var all = await repository.GetForUserAsync("default", TestContext.Current.CancellationToken);
        all.Count.ShouldBe(1);
        all[0].WinnerCode.ShouldBe("FRA");
        all[0].LoserCode.ShouldBe("DEU");
    }

    [Fact]
    public async Task ClearAsync_RemovesAllForUser()
    {
        await using var context = new AppDbContext(Options(Guid.NewGuid().ToString()));
        var repository = new MatchVoteRepository(context);

        await repository.AddVoteAsync(new MatchVote { UserId = "default", WinnerCode = "A", LoserCode = "B" }, TestContext.Current.CancellationToken);
        await repository.AddVoteAsync(new MatchVote { UserId = "default", WinnerCode = "B", LoserCode = "C" }, TestContext.Current.CancellationToken);

        var removed = await repository.ClearAsync("default", TestContext.Current.CancellationToken);

        removed.ShouldBe(2);
        (await repository.GetForUserAsync("default", TestContext.Current.CancellationToken)).Count.ShouldBe(0);
    }
}
