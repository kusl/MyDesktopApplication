using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Repositories;

public class MatchVoteRepository : Repository<MatchVote>, IMatchVoteRepository
{
    public MatchVoteRepository(AppDbContext context) : base(context)
    {
    }

    public async Task<IReadOnlyList<MatchVote>> GetForUserAsync(string userId, CancellationToken ct = default)
        => await DbSet.AsNoTracking()
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.VotedAt)
            .ToListAsync(ct);

    public Task AddVoteAsync(MatchVote vote, CancellationToken ct = default) => AddAsync(vote, ct);

    public async Task<int> ClearAsync(string userId, CancellationToken ct = default)
    {
        var rows = await DbSet.Where(v => v.UserId == userId).ToListAsync(ct);
        DbSet.RemoveRange(rows);
        await Context.SaveChangesAsync(ct);
        return rows.Count;
    }
}
