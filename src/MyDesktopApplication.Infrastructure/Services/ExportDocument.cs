using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Infrastructure.Services;

internal sealed record ExportDocument
{
    public int? FormatVersion { get; init; }
    public int? Version { get; init; }
    public Guid? ExportId { get; init; }
    public DateTimeOffset? ExportedAt { get; init; }
    public string? AppVersion { get; init; }
    public string? UserId { get; init; }
    public SettingsRecord? Settings { get; init; }
    public GameStateRecord? GameState { get; init; }
    public List<QuizAnswerRecord>? QuizAnswers { get; init; }
    public List<SwipeVoteRecord>? SwipeVotes { get; init; }
    public List<MatchVoteRecord>? MatchVotes { get; init; }
}

internal sealed record SettingsRecord
{
    public Guid? Id { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public bool SoundEnabled { get; init; }
    public bool HapticsEnabled { get; init; }
    public bool ReduceMotion { get; init; }
    public bool CaptureContextEnabled { get; init; }
    public bool PermissionsAsked { get; init; }
}

internal sealed record GameStateRecord
{
    public Guid? Id { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public int CurrentScore { get; init; }
    public int HighScore { get; init; }
    public int CurrentStreak { get; init; }
    public int BestStreak { get; init; }
    public int TotalCorrect { get; init; }
    public int TotalAnswered { get; init; }
    public int? LegacyCorrect { get; init; }
    public int? LegacyAnswered { get; init; }
    public QuestionType? SelectedQuestionType { get; init; }
}

internal sealed record QuizAnswerRecord
{
    public Guid? Id { get; init; }
    public DateTimeOffset? AnsweredAt { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public QuestionType? QuestionType { get; init; }
    public string? Country1Code { get; init; }
    public string? Country2Code { get; init; }
    public string? SelectedCode { get; init; }
    public string? CorrectCode { get; init; }
    public bool? IsCorrect { get; init; }
    public ContextSnapshot? Context { get; init; }
}

internal sealed record SwipeVoteRecord
{
    public Guid? Id { get; init; }
    public DateTimeOffset? VotedAt { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CountryCode { get; init; }
    public bool? Liked { get; init; }
    public ContextSnapshot? Context { get; init; }
}

internal sealed record MatchVoteRecord
{
    public Guid? Id { get; init; }
    public DateTimeOffset? VotedAt { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? WinnerCode { get; init; }
    public string? LoserCode { get; init; }
    public ContextSnapshot? Context { get; init; }
}
