using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Infrastructure.Repositories;

namespace MyDesktopApplication.Integration.Tests;

internal static class SampleHistory
{
    public static readonly DateTimeOffset Start = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public static SwipeVote Swipe(string code, bool liked, int second = 0) => new()
    {
        CountryCode = code,
        Liked = liked,
        VotedAt = Start.AddSeconds(second)
    };

    public static MatchVote Match(string winner, string loser, int second = 0) => new()
    {
        WinnerCode = winner,
        LoserCode = loser,
        VotedAt = Start.AddSeconds(second)
    };

    public static QuizAnswer Answer(bool isCorrect, int second = 0) => new()
    {
        QuestionType = QuestionType.Gdp,
        Country1Code = "FRA",
        Country2Code = "DEU",
        SelectedCode = isCorrect ? "DEU" : "FRA",
        CorrectCode = "DEU",
        IsCorrect = isCorrect,
        AnsweredAt = Start.AddSeconds(second)
    };

    public static ContextSnapshot Context() => new(
        Guid.CreateVersion7(Start),
        Start,
        new LocationReading(CaptureStatus.Captured, 40.7128, -74.006, 12.5, fixTime: Start, provider: "gps"),
        [.. SensorReading.AllMissing(CaptureStatus.Unavailable).Skip(1)
            .Prepend(SensorReading.Captured(SensorKind.Accelerometer, [0.1, 9.8, 0.3], 3))],
        new BatteryReading(CaptureStatus.Captured, 81, true),
        NetworkReading.Captured(NetworkKind.Wifi));

    public static async Task AddAsync(TestDatabase database, CancellationToken ct)
    {
        var swipe = Swipe("FRA", liked: true);
        swipe.Context = Context();
        await new SwipeVoteRepository(database).AddAsync(swipe, ct);
        await new SwipeVoteRepository(database).AddAsync(Swipe("DEU", liked: false, second: 1), ct);
        await new MatchVoteRepository(database).AddAsync(Match("FRA", "DEU", second: 2), ct);

        var answers = new QuizAnswerRepository(database);
        var progress = new GameState();
        bool[] results = [true, true, false];
        for (var i = 0; i < results.Length; i++)
        {
            progress.RecordAnswer(results[i]);
            await answers.AddAsync(Answer(results[i], second: 3 + i), progress, ct);
        }
    }
}
