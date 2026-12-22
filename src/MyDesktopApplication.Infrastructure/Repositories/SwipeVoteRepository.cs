using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Repositories;

public sealed class SwipeVoteRepository : EventRepository<SwipeVote>, ISwipeVoteRepository
{
    public SwipeVoteRepository(IDbContextFactory<AppDbContext> contexts) : base(contexts, vote => vote.VotedAt)
    {
    }
}
