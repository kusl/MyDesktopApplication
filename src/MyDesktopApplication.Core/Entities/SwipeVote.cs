namespace MyDesktopApplication.Core.Entities;

public class SwipeVote : EntityBase
{
    public string UserId { get; set; } = "default";
    public string CountryCode { get; set; } = string.Empty;
    public bool Liked { get; set; }
    public DateTime VotedAt { get; set; } = DateTime.UtcNow;
}
