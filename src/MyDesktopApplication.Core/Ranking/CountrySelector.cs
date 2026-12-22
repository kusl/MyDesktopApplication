using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Ranking;

public static class CountrySelector
{
    public static Country NextSwipe(
        IReadOnlyList<Country> countries,
        IReadOnlyDictionary<string, DateTimeOffset> lastSeen,
        Random random,
        string? exclude = null,
        int poolSize = 12)
    {
        ArgumentNullException.ThrowIfNull(countries);
        if (countries.Count == 0)
            throw new ArgumentException("No countries available.", nameof(countries));

        var candidates = countries.Where(c => c.Code != exclude).ToList();
        if (candidates.Count == 0)
            candidates = [.. countries];

        var pool = candidates
            .OrderBy(c => lastSeen.ContainsKey(c.Code))
            .ThenBy(c => lastSeen.TryGetValue(c.Code, out var t) ? t : DateTimeOffset.MinValue)
            .ThenBy(_ => random.Next())
            .Take(Math.Clamp(poolSize, 1, candidates.Count))
            .ToList();

        return pool[random.Next(pool.Count)];
    }

    public static (Country Left, Country Right) NextMatch(
        IReadOnlyList<Country> countries,
        IReadOnlyDictionary<string, int> matchCounts,
        IReadOnlyDictionary<string, double> ratings,
        Random random,
        int opponentPool = 8)
    {
        ArgumentNullException.ThrowIfNull(countries);
        if (countries.Count < 2)
            throw new ArgumentException("Need at least two countries.", nameof(countries));

        var left = countries
            .OrderBy(c => matchCounts.GetValueOrDefault(c.Code))
            .ThenBy(_ => random.Next())
            .First();

        var leftRating = ratings.TryGetValue(left.Code, out var lr) ? lr : EloRatingService.DefaultRating;

        var opponents = countries
            .Where(c => c.Code != left.Code)
            .OrderBy(c => Math.Abs((ratings.TryGetValue(c.Code, out var r) ? r : EloRatingService.DefaultRating) - leftRating))
            .ThenBy(_ => random.Next())
            .Take(Math.Clamp(opponentPool, 1, countries.Count - 1))
            .ToList();

        var right = opponents[random.Next(opponents.Count)];
        return (left, right);
    }
}
