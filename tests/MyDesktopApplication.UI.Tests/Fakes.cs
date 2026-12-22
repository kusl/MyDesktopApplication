using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using NSubstitute;

namespace MyDesktopApplication.UI.Tests;

internal static class Fakes
{
    public static readonly DateTimeOffset Now = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public static ISwipeVoteRepository Swipes(params SwipeVote[] votes)
    {
        var repository = Substitute.For<ISwipeVoteRepository>();
        repository.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<SwipeVote>>(votes));
        repository.CountAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(votes.Length));
        return repository;
    }

    public static IMatchVoteRepository Matches(params MatchVote[] votes)
    {
        var repository = Substitute.For<IMatchVoteRepository>();
        repository.GetForUserAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<MatchVote>>(votes));
        repository.CountAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(votes.Length));
        return repository;
    }

    public static IGameStateRepository Game(GameState state)
    {
        var repository = Substitute.For<IGameStateRepository>();
        repository.GetOrCreateAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(state));
        return repository;
    }

    public static SwipeVote Swipe(string code, bool liked) => new() { CountryCode = code, Liked = liked, VotedAt = Now };

    public static MatchVote Match(string winner, string loser) => new() { WinnerCode = winner, LoserCode = loser, VotedAt = Now };
}
