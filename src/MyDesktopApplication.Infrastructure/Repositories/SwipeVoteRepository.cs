using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Repositories;

public class SwipeVoteRepository : Repository<SwipeVote>, ISwipeVoteRepository
{
    public SwipeVoteRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<SwipeVote>> GetForUserAsync(string userId, CancellationToken ct = default)
        => await DbSet.AsNoTracking()
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.VotedAt)
            .ToListAsync(ct);

    public Task AddVoteAsync(SwipeVote vote, CancellationToken ct = default) => AddAsync(vote, ct);

    public async Task<int> ClearAsync(string userId, CancellationToken ct = default)
    {
        var rows = await DbSet.Where(v => v.UserId == userId).ToListAsync(ct);
        DbSet.RemoveRange(rows);
        await Context.SaveChangesAsync(ct);
        return rows.Count;
    }
}
