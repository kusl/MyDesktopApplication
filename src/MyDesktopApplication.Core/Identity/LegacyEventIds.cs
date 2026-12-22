using MyDesktopApplication.Core.Time;

namespace MyDesktopApplication.Core.Identity;

public static class LegacyEventIds
{
    public static Guid ForSwipe(string countryCode, bool liked, DateTimeOffset votedAt)
        => Uuid7.FromContent(votedAt, $"swipe|{countryCode}|{(liked ? 1 : 0)}|{UtcTimestamp.Format(votedAt)}");

    public static Guid ForMatch(string winnerCode, string loserCode, DateTimeOffset votedAt)
        => Uuid7.FromContent(votedAt, $"match|{winnerCode}|{loserCode}|{UtcTimestamp.Format(votedAt)}");

    public static Guid ForGameState(string userId, DateTimeOffset createdAt)
        => Uuid7.FromContent(createdAt, $"gamestate|{userId}|{UtcTimestamp.Format(createdAt)}");
}
