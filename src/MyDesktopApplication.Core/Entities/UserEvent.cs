using MyDesktopApplication.Core.Context;

namespace MyDesktopApplication.Core.Entities;

public abstract class UserEvent : EntityBase
{
    public string UserId { get; set; } = "default";
    public ContextSnapshot? Context { get; set; }
    public abstract DateTimeOffset OccurredAt { get; }
}
