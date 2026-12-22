using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Observability;

namespace MyDesktopApplication.Infrastructure.Services;

public sealed class HistoryResetService : IHistoryResetService
{
    private readonly IDbContextFactory<AppDbContext> _contexts;
    private readonly IGameTelemetry? _telemetry;

    public HistoryResetService(IDbContextFactory<AppDbContext> contexts, IGameTelemetry? telemetry = null)
    {
        _contexts = contexts;
        _telemetry = telemetry;
    }

    public async Task<int> DeleteAllAsync(string userId, CancellationToken ct = default)
    {
        using var activity = AppTelemetry.ActivitySource.StartActivity("History.DeleteAll");

        await using var context = await _contexts.CreateDbContextAsync(ct);
        await using var transaction = await context.Database.BeginTransactionAsync(ct);

        var deleted = await context.QuizAnswers.Where(e => e.UserId == userId).ExecuteDeleteAsync(ct)
            + await context.SwipeVotes.Where(e => e.UserId == userId).ExecuteDeleteAsync(ct)
            + await context.MatchVotes.Where(e => e.UserId == userId).ExecuteDeleteAsync(ct);

        var state = await context.GameStates.FirstOrDefaultAsync(g => g.UserId == userId, ct);
        state?.Clear();
        await context.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        activity?.SetTag("history.deleted", deleted);
        _telemetry?.RecordHistoryDeleted(deleted);
        return deleted;
    }
}
