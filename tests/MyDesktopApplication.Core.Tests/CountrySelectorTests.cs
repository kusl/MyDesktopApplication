using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Ranking;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class CountrySelectorTests
{
    private static List<Country> Make(int count) => Enumerable.Range(0, count)
        .Select(i => new Country { Code = $"C{i:00}", Name = $"Country {i}", Iso2 = "AA" })
        .ToList();

    [Fact]
    public void NextSwipe_NeverReturnsExcluded()
    {
        var countries = Make(20);
        var rng = new Random(7);

        for (var i = 0; i < 40; i++)
        {
            var pick = CountrySelector.NextSwipe(countries, new Dictionary<string, DateTimeOffset>(), rng, exclude: "C05");
            pick.Code.ShouldNotBe("C05");
        }
    }

    [Fact]
    public void NextSwipe_PrefersUnseenOverSeen()
    {
        var countries = Make(20);
        var seen = new Dictionary<string, DateTimeOffset>();
        for (var i = 0; i < 5; i++)
            seen[$"C{i:00}"] = DateTimeOffset.UtcNow;
        var rng = new Random(11);

        for (var i = 0; i < 40; i++)
        {
            var pick = CountrySelector.NextSwipe(countries, seen, rng);
            seen.ContainsKey(pick.Code).ShouldBeFalse();
        }
    }

    [Fact]
    public void NextMatch_ReturnsTwoDistinct()
    {
        var countries = Make(20);
        var rng = new Random(3);

        var (left, right) = CountrySelector.NextMatch(
            countries, new Dictionary<string, int>(), new Dictionary<string, double>(), rng);

        left.Code.ShouldNotBe(right.Code);
    }

    [Fact]
    public void NextMatch_FirstCountryIsLeastPlayed()
    {
        var countries = Make(20);
        var counts = countries.ToDictionary(c => c.Code, c => c.Code == "C13" ? 0 : 9);
        var rng = new Random(5);

        var (left, _) = CountrySelector.NextMatch(
            countries, counts, new Dictionary<string, double>(), rng);

        left.Code.ShouldBe("C13");
    }
}
