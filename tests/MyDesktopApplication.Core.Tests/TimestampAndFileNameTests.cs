using System.Text.Json;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Core.Serialization;
using MyDesktopApplication.Core.Time;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Core.Tests;

public class TimestampAndFileNameTests
{
    private static readonly DateTimeOffset Local = new(2026, 3, 4, 1, 6, 7, TimeSpan.FromHours(2));

    [Fact]
    public void Format_ConvertsToUtcAndEndsWithZ()
    {
        UtcTimestamp.Format(Local).ShouldBe("2026-03-03T23:06:07.0000000Z");
    }

    [Theory]
    [InlineData("2026-03-03T23:06:07Z")]
    [InlineData("2026-03-03T23:06:07.0000000Z")]
    [InlineData("2026-03-04T01:06:07+02:00")]
    [InlineData("2026-03-03 23:06:07")]
    public void Parse_AlwaysReturnsUtc(string text)
    {
        var value = UtcTimestamp.Parse(text);

        value.ShouldBe(Local);
        value.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public void Json_WritesUtcWithTrailingZ()
    {
        JsonSerializer.Serialize(Local, HistoryJson.Compact).ShouldBe("\"2026-03-03T23:06:07.0000000Z\"");
    }

    [Theory]
    [InlineData(BackupFormat.Json, "countryquiz-data-2026-03-03-23-06-07.json")]
    [InlineData(BackupFormat.Sqlite, "countryquiz-data-2026-03-03-23-06-07.db")]
    public void CreateFileName_UsesUtcAndOneExtension(BackupFormat format, string expected)
    {
        var name = format.CreateFileName(Local);

        name.ShouldBe(expected);
        name.Count(character => character == '.').ShouldBe(1);
    }
}
