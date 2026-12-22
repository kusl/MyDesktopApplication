using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Ranking;

public static class EloRatingService
{
    public const double DefaultRating = 1500.0;
    public const double KFactor = 32.0;
    public const double Scale = 400.0;

    public static IReadOnlyDictionary<string, double> Rate(IEnumerable<MatchVote> votes)
    {
        var ratings = new Dictionary<string, double>();

        foreach (var vote in votes.OrderBy(v => v.VotedAt).ThenBy(v => v.Id))
            Apply(ratings, vote.WinnerCode, vote.LoserCode);

        return ratings;
    }

    public static void Apply(IDictionary<string, double> ratings, string winner, string loser)
    {
        var rw = ratings.TryGetValue(winner, out var w) ? w : DefaultRating;
        var rl = ratings.TryGetValue(loser, out var l) ? l : DefaultRating;

        var expectedWin = 1.0 / (1.0 + Math.Pow(10.0, (rl - rw) / Scale));

        ratings[winner] = rw + KFactor * (1.0 - expectedWin);
        ratings[loser] = rl + KFactor * (0.0 - (1.0 - expectedWin));
    }
}
