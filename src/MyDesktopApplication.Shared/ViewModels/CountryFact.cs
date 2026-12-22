using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Shared.ViewModels;

public sealed record CountryFact(string Label, string Value)
{
    public static IReadOnlyList<CountryFact> For(Country? country)
        => country is null
            ? []
            : [.. Enum.GetValues<QuestionType>().Select(type =>
                new CountryFact(type.GetShortLabel(), type.FormatValue(type.GetValue(country))))];
}
