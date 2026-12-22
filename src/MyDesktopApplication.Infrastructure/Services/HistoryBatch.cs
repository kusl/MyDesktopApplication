using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Infrastructure.Services;

internal sealed record HistoryBatch(
    IReadOnlyList<QuizAnswer> QuizAnswers,
    IReadOnlyList<SwipeVote> SwipeVotes,
    IReadOnlyList<MatchVote> MatchVotes,
    GameState? GameState);
