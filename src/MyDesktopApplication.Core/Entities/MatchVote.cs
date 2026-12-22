namespace MyDesktopApplication.Core.Entities;

public class MatchVote : UserEvent
{
    public string WinnerCode { get; set; } = string.Empty;
    public string LoserCode { get; set; } = string.Empty;
    public DateTimeOffset VotedAt { get; set; } = DateTimeOffset.UtcNow;

    public override DateTimeOffset OccurredAt => VotedAt;
}
