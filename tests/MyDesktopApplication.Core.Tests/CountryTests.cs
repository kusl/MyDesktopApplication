using MyDesktopApplication.Core.Entities;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class CountryTests
{
    [Fact]
    public void Summary_ShowsOneCurrencySign()
    {
        var country = new Country
        {
            Code = "FRA",
            Name = "France",
            Iso2 = "FR",
            Continent = "Europe",
            Population = 68_000_000,
            GdpTotal = 3_030_904,
            GdpPerCapita = 44_460
        };

        var summary = country.GetSummary();

        summary.ShouldContain("France");
        summary.ShouldNotContain("$$");
    }

    [Fact]
    public void Gdp_IsStoredInMillionsAndShownInFull()
    {
        var country = new Country { Code = "FRA", Name = "France", Iso2 = "FR", GdpTotal = 3_030_904 };

        QuestionType.Gdp.FormatValue(QuestionType.Gdp.GetValue(country)).ShouldBe("$3.031T");
    }
}
