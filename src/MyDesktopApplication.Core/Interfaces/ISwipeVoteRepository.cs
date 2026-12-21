using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Interfaces;

public interface ISwipeVoteRepository : IRepository<SwipeVote>
{
    Task<IReadOnlyList<SwipeVote>> GetForUserAsync(string userId, CancellationToken ct = default);
    Task AddVoteAsync(SwipeVote vote, CancellationToken ct = default);
    Task<int> ClearAsync(string userId, CancellationToken ct = default);
}
