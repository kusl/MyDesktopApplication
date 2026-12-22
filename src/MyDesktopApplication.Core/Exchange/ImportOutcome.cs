namespace MyDesktopApplication.Core.Exchange;

public readonly record struct MergeCount(int Added, int Skipped)
{
    public static MergeCount operator +(MergeCount left, MergeCount right)
        => new(left.Added + right.Added, left.Skipped + right.Skipped);
}

public sealed record ImportSummary(MergeCount QuizAnswers, MergeCount SwipeVotes, MergeCount MatchVotes)
{
    public MergeCount Total => QuizAnswers + SwipeVotes + MatchVotes;
}

public sealed record ImportRejected(string Reason);

public union ImportOutcome(ImportSummary, ImportRejected);
