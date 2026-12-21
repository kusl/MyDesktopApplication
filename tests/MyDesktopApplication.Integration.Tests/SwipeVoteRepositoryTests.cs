using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Repositories;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public class SwipeVoteRepositoryTests
{
    private static DbContextOptions<AppDbContext> Options(string databaseName) =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

    [Fact]
    public async Task AddVoteAsync_PersistsVote()
    {
        await using var context = new AppDbContext(Options(Guid.NewGuid().ToString()));
        var repository = new SwipeVoteRepository(context);

        await repository.AddVoteAsync(
            new SwipeVote { UserId = "default", CountryCode = "FRA", Liked = true },
            TestContext.Current.CancellationToken);

        var all = await repository.GetForUserAsync("default", TestContext.Current.CancellationToken);
        all.Count.ShouldBe(1);
        all[0].CountryCode.ShouldBe("FRA");
        all[0].Liked.ShouldBeTrue();
    }

    [Fact]
    public async Task GetForUserAsync_OrdersByVotedAt()
    {
        await using var context = new AppDbContext(Options(Guid.NewGuid().ToString()));
        var repository = new SwipeVoteRepository(context);
        var now = DateTime.UtcNow;

        await repository.AddVoteAsync(new SwipeVote { UserId = "default", CountryCode = "B", VotedAt = now.AddMinutes(5) }, TestContext.Current.CancellationToken);
        await repository.AddVoteAsync(new SwipeVote { UserId = "default", CountryCode = "A", VotedAt = now }, TestContext.Current.CancellationToken);

        var all = await repository.GetForUserAsync("default", TestContext.Current.CancellationToken);
        all[0].CountryCode.ShouldBe("A");
        all[1].CountryCode.ShouldBe("B");
    }

    [Fact]
    public async Task ClearAsync_RemovesOnlyThatUser()
    {
        await using var context = new AppDbContext(Options(Guid.NewGuid().ToString()));
        var repository = new SwipeVoteRepository(context);

        await repository.AddVoteAsync(new SwipeVote { UserId = "default", CountryCode = "A" }, TestContext.Current.CancellationToken);
        await repository.AddVoteAsync(new SwipeVote { UserId = "other", CountryCode = "B" }, TestContext.Current.CancellationToken);

        var removed = await repository.ClearAsync("default", TestContext.Current.CancellationToken);

        removed.ShouldBe(1);
        (await repository.GetForUserAsync("default", TestContext.Current.CancellationToken)).Count.ShouldBe(0);
        (await repository.GetForUserAsync("other", TestContext.Current.CancellationToken)).Count.ShouldBe(1);
    }
}
