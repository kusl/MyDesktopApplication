namespace MyDesktopApplication.Core.Entities;

public class MatchVote : EntityBase
{
    public string UserId { get; set; } = "default";
    public string WinnerCode { get; set; } = string.Empty;
    public string LoserCode { get; set; } = string.Empty;
    public DateTime VotedAt { get; set; } = DateTime.UtcNow;
}
