using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Observability;

namespace MyDesktopApplication.Infrastructure.Repositories;

public sealed class GameStateRepository : IGameStateRepository
{
    private readonly IDbContextFactory<AppDbContext> _contexts;
    private readonly ILogger<GameStateRepository> _logger;

    public GameStateRepository(IDbContextFactory<AppDbContext> contexts, ILogger<GameStateRepository>? logger = null)
    {
        _contexts = contexts;
        _logger = logger ?? NullLogger<GameStateRepository>.Instance;
    }

    public async Task<GameState> GetOrCreateAsync(string userId, CancellationToken ct = default)
    {
        using var activity = AppTelemetry.ActivitySource.StartActivity("GameState.GetOrCreate");

        await using var context = await _contexts.CreateDbContextAsync(ct);
        var state = await context.GameStates.AsNoTracking().FirstOrDefaultAsync(g => g.UserId == userId, ct);
        activity?.SetTag("gamestate.created", state is null);
        if (state is not null)
        {
            _logger.LogDebug("Loaded game state with score {Score}", state.CurrentScore);
            return state;
        }

        state = new GameState { UserId = userId };
        context.GameStates.Add(state);
        await context.SaveChangesAsync(ct);
        _logger.LogInformation("Created a new game state");
        return state;
    }

    public async Task SaveAsync(GameState gameState, CancellationToken ct = default)
    {
        await using var context = await _contexts.CreateDbContextAsync(ct);
        await UpsertAsync(context, gameState, ct);
        await context.SaveChangesAsync(ct);
    }

    internal static async Task UpsertAsync(AppDbContext context, GameState gameState, CancellationToken ct)
    {
        var stored = await context.GameStates.FirstOrDefaultAsync(g => g.UserId == gameState.UserId, ct);
        if (stored is null)
            context.GameStates.Add(gameState);
        else
            stored.CopyFrom(gameState);
    }
}
