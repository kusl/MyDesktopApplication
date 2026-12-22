namespace MyDesktopApplication.Core.Entities;

public class SwipeVote : UserEvent
{
    public string CountryCode { get; set; } = string.Empty;
    public bool Liked { get; set; }
    public DateTimeOffset VotedAt { get; set; } = DateTimeOffset.UtcNow;

    public override DateTimeOffset OccurredAt => VotedAt;
}
