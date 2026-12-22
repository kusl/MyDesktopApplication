using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Repositories;

public abstract class EventRepository<TEvent> : IEventRepository<TEvent> where TEvent : UserEvent
{
    private readonly Expression<Func<TEvent, DateTimeOffset>> _occurredAt;

    protected EventRepository(
        IDbContextFactory<AppDbContext> contexts,
        Expression<Func<TEvent, DateTimeOffset>> occurredAt)
    {
        Contexts = contexts;
        _occurredAt = occurredAt;
    }

    protected IDbContextFactory<AppDbContext> Contexts { get; }

    public async Task<IReadOnlyList<TEvent>> GetForUserAsync(string userId, CancellationToken ct = default)
    {
        await using var context = await Contexts.CreateDbContextAsync(ct);
        return await context.Set<TEvent>()
            .AsNoTracking()
            .Where(e => e.UserId == userId)
            .OrderBy(_occurredAt)
            .ThenBy(e => e.Id)
            .ToListAsync(ct);
    }

    public async Task<int> CountAsync(string userId, CancellationToken ct = default)
    {
        await using var context = await Contexts.CreateDbContextAsync(ct);
        return await context.Set<TEvent>().CountAsync(e => e.UserId == userId, ct);
    }

    public async Task AddAsync(TEvent entry, CancellationToken ct = default)
    {
        await using var context = await Contexts.CreateDbContextAsync(ct);
        context.Set<TEvent>().Add(entry);
        await context.SaveChangesAsync(ct);
    }
}
