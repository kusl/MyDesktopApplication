using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Core.Progress;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Services;

internal static class HistoryMerger
{
    public static async Task<ImportSummary> MergeAsync(
        AppDbContext context,
        string userId,
        HistoryBatch batch,
        CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var summary = new ImportSummary(
            await AddMissingAsync(context, userId, batch.QuizAnswers, ct),
            await AddMissingAsync(context, userId, batch.SwipeVotes, ct),
            await AddMissingAsync(context, userId, batch.MatchVotes, ct));
        await context.SaveChangesAsync(ct);

        var state = await context.GameStates.FirstOrDefaultAsync(g => g.UserId == userId, ct);
        if (state is null)
        {
            state = new GameState { UserId = userId };
            context.GameStates.Add(state);
        }

        var answers = await context.QuizAnswers.AsNoTracking().Where(a => a.UserId == userId).ToListAsync(ct);
        GameStateReconciler.Reconcile(state, batch.GameState, answers);
        await context.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return summary;
    }

    private static async Task<MergeCount> AddMissingAsync<TEvent>(
        AppDbContext context,
        string userId,
        IReadOnlyList<TEvent> incoming,
        CancellationToken ct) where TEvent : UserEvent
    {
        var known = (await context.Set<TEvent>().Select(e => e.Id).ToListAsync(ct)).ToHashSet();
        var added = 0;
        foreach (var entry in incoming)
        {
            if (!known.Add(entry.Id))
                continue;
            entry.UserId = userId;
            context.Add(entry);
            added++;
        }

        return new MergeCount(added, incoming.Count - added);
    }
}
