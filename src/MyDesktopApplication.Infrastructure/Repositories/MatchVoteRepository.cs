using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Repositories;

public sealed class MatchVoteRepository : EventRepository<MatchVote>, IMatchVoteRepository
{
    public MatchVoteRepository(IDbContextFactory<AppDbContext> contexts) : base(contexts, vote => vote.VotedAt)
    {
    }
}
