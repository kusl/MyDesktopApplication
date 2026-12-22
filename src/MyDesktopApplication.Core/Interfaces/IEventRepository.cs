using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Interfaces;

public interface IEventRepository<TEvent> where TEvent : UserEvent
{
    Task<IReadOnlyList<TEvent>> GetForUserAsync(string userId, CancellationToken ct = default);
    Task<int> CountAsync(string userId, CancellationToken ct = default);
    Task AddAsync(TEvent entry, CancellationToken ct = default);
}
