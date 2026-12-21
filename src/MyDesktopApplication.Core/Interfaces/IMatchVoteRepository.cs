using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Interfaces;

public interface IMatchVoteRepository : IRepository<MatchVote>
{
    Task<IReadOnlyList<MatchVote>> GetForUserAsync(string userId, CancellationToken ct = default);
    Task AddVoteAsync(MatchVote vote, CancellationToken ct = default);
    Task<int> ClearAsync(string userId, CancellationToken ct = default);
}
