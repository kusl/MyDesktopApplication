using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Identity;

namespace MyDesktopApplication.Infrastructure.Services;

internal static class ExportDocumentMapper
{
    public const int CurrentVersion = 2;
    public const int FirstVersionWithIds = 2;

    private const int MaxCodeLength = 8;

    public static SettingsRecord ToRecord(AppSettings settings) => new()
    {
        Id = settings.Id,
        CreatedAt = settings.CreatedAt,
        UpdatedAt = settings.UpdatedAt,
        SoundEnabled = settings.SoundEnabled,
        HapticsEnabled = settings.HapticsEnabled,
        ReduceMotion = settings.ReduceMotion,
        CaptureContextEnabled = settings.CaptureContextEnabled,
        PermissionsAsked = settings.PermissionsAsked
    };

    public static GameStateRecord ToRecord(GameState state) => new()
    {
        Id = state.Id,
        CreatedAt = state.CreatedAt,
        UpdatedAt = state.UpdatedAt,
        CurrentScore = state.CurrentScore,
        HighScore = state.HighScore,
        CurrentStreak = state.CurrentStreak,
        BestStreak = state.BestStreak,
        TotalCorrect = state.TotalCorrect,
        TotalAnswered = state.TotalAnswered,
        LegacyCorrect = state.LegacyCorrect,
        LegacyAnswered = state.LegacyAnswered,
        SelectedQuestionType = state.SelectedQuestionType
    };

    public static QuizAnswerRecord ToRecord(QuizAnswer answer) => new()
    {
        Id = answer.Id,
        AnsweredAt = answer.AnsweredAt,
        CreatedAt = answer.CreatedAt,
        UpdatedAt = answer.UpdatedAt,
        QuestionType = answer.QuestionType,
        Country1Code = answer.Country1Code,
        Country2Code = answer.Country2Code,
        SelectedCode = answer.SelectedCode,
        CorrectCode = answer.CorrectCode,
        IsCorrect = answer.IsCorrect,
        Context = ContextOf(answer)
    };

    public static SwipeVoteRecord ToRecord(SwipeVote vote) => new()
    {
        Id = vote.Id,
        VotedAt = vote.VotedAt,
        CreatedAt = vote.CreatedAt,
        UpdatedAt = vote.UpdatedAt,
        CountryCode = vote.CountryCode,
        Liked = vote.Liked,
        Context = ContextOf(vote)
    };

    public static MatchVoteRecord ToRecord(MatchVote vote) => new()
    {
        Id = vote.Id,
        VotedAt = vote.VotedAt,
        CreatedAt = vote.CreatedAt,
        UpdatedAt = vote.UpdatedAt,
        WinnerCode = vote.WinnerCode,
        LoserCode = vote.LoserCode,
        Context = ContextOf(vote)
    };

    public static HistoryBatch ToBatch(ExportDocument document)
    {
        var hasIds = GetVersion(document) >= FirstVersionWithIds;
        return new HistoryBatch(
            [.. (document.QuizAnswers ?? []).Select(ToEntity)],
            [.. (document.SwipeVotes ?? []).Select(record => ToEntity(record, hasIds))],
            [.. (document.MatchVotes ?? []).Select(record => ToEntity(record, hasIds))],
            document.GameState is null ? null : ToEntity(document.GameState));
    }

    public static int GetVersion(ExportDocument document) => document.FormatVersion ?? document.Version ?? 0;

    private static QuizAnswer ToEntity(QuizAnswerRecord record)
    {
        var at = Require(record.AnsweredAt, "answeredAt");
        return new QuizAnswer
        {
            Id = RequireId(record.Id),
            AnsweredAt = at,
            CreatedAt = record.CreatedAt ?? at,
            UpdatedAt = record.UpdatedAt ?? at,
            QuestionType = Require(record.QuestionType, "questionType"),
            Country1Code = RequireCode(record.Country1Code),
            Country2Code = RequireCode(record.Country2Code),
            SelectedCode = RequireCode(record.SelectedCode),
            CorrectCode = RequireCode(record.CorrectCode),
            IsCorrect = Require(record.IsCorrect, "isCorrect"),
            Context = record.Context
        };
    }

    private static SwipeVote ToEntity(SwipeVoteRecord record, bool hasIds)
    {
        var at = Require(record.VotedAt, "votedAt");
        var code = RequireCode(record.CountryCode);
        var liked = Require(record.Liked, "liked");
        return new SwipeVote
        {
            Id = hasIds ? RequireId(record.Id) : LegacyEventIds.ForSwipe(code, liked, at),
            VotedAt = at,
            CreatedAt = record.CreatedAt ?? at,
            UpdatedAt = record.UpdatedAt ?? at,
            CountryCode = code,
            Liked = liked,
            Context = record.Context
        };
    }

    private static MatchVote ToEntity(MatchVoteRecord record, bool hasIds)
    {
        var at = Require(record.VotedAt, "votedAt");
        var winner = RequireCode(record.WinnerCode);
        var loser = RequireCode(record.LoserCode);
        return new MatchVote
        {
            Id = hasIds ? RequireId(record.Id) : LegacyEventIds.ForMatch(winner, loser, at),
            VotedAt = at,
            CreatedAt = record.CreatedAt ?? at,
            UpdatedAt = record.UpdatedAt ?? at,
            WinnerCode = winner,
            LoserCode = loser,
            Context = record.Context
        };
    }

    private static GameState ToEntity(GameStateRecord record)
    {
        int[] counts =
        [
            record.CurrentScore, record.HighScore, record.CurrentStreak, record.BestStreak,
            record.TotalCorrect, record.TotalAnswered, record.LegacyCorrect ?? 0, record.LegacyAnswered ?? 0
        ];
        if (counts.Any(count => count < 0))
            throw new ArgumentException("Scores cannot be negative.");

        return new GameState
        {
            CurrentScore = record.CurrentScore,
            HighScore = record.HighScore,
            CurrentStreak = record.CurrentStreak,
            BestStreak = record.BestStreak,
            TotalCorrect = record.TotalCorrect,
            TotalAnswered = record.TotalAnswered,
            LegacyCorrect = record.LegacyCorrect ?? record.TotalCorrect,
            LegacyAnswered = record.LegacyAnswered ?? record.TotalAnswered,
            SelectedQuestionType = record.SelectedQuestionType
        };
    }

    private static ContextSnapshot ContextOf(UserEvent entry)
        => entry.Context ?? ContextSnapshot.Missing(entry.Id, entry.OccurredAt, CaptureStatus.NotAsked);

    private static Guid RequireId(Guid? id)
        => id is { } value && Uuid7.IsValid(value)
            ? value
            : throw new ArgumentException("A record has no valid UUIDv7 id.");

    private static T Require<T>(T? value, string name) where T : struct
        => value ?? throw new ArgumentException($"A record is missing {name}.");

    private static string RequireCode(string? code)
        => code is { Length: > 0 and <= MaxCodeLength }
            ? code
            : throw new ArgumentException("A record has no valid country code.");
}
