using MyDesktopApplication.Core.Identity;

namespace MyDesktopApplication.Core.Entities;

public abstract class EntityBase
{
    public Guid Id { get; set; } = Uuid7Generator.Shared.Next();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
