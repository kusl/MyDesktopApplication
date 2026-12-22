using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Ranking;

public readonly record struct SwipeRanking(string CountryCode, double Score, int Likes, int Dislikes);

public static class SwipeRankingService
{
    public const double HalfLifeDays = 7.0;

    public static IReadOnlyList<SwipeRanking> Rank(IEnumerable<SwipeVote> votes, DateTimeOffset now)
    {
        var scores = new Dictionary<string, double>();
        var likes = new Dictionary<string, int>();
        var dislikes = new Dictionary<string, int>();

        foreach (var vote in votes)
        {
            var ageDays = Math.Max(0.0, (now - vote.VotedAt).TotalDays);
            var weight = Math.Pow(2.0, -ageDays / HalfLifeDays);
            var signed = vote.Liked ? weight : -weight;

            scores[vote.CountryCode] = scores.GetValueOrDefault(vote.CountryCode) + signed;
            if (vote.Liked)
                likes[vote.CountryCode] = likes.GetValueOrDefault(vote.CountryCode) + 1;
            else
                dislikes[vote.CountryCode] = dislikes.GetValueOrDefault(vote.CountryCode) + 1;
        }

        return scores
            .Select(kv => new SwipeRanking(
                kv.Key,
                kv.Value,
                likes.GetValueOrDefault(kv.Key),
                dislikes.GetValueOrDefault(kv.Key)))
            .OrderByDescending(r => r.Score)
            .ThenByDescending(r => r.Likes)
            .ThenBy(r => r.CountryCode, StringComparer.Ordinal)
            .ToList();
    }
}
