using Microsoft.EntityFrameworkCore;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;

namespace MyDesktopApplication.Infrastructure.Repositories;

public sealed class AppSettingsRepository : IAppSettingsRepository
{
    private readonly IDbContextFactory<AppDbContext> _contexts;

    public AppSettingsRepository(IDbContextFactory<AppDbContext> contexts) => _contexts = contexts;

    public async Task<AppSettings> GetOrCreateAsync(string userId, CancellationToken ct = default)
    {
        await using var context = await _contexts.CreateDbContextAsync(ct);
        var settings = await context.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
        if (settings is not null)
            return settings;

        settings = new AppSettings { UserId = userId };
        context.AppSettings.Add(settings);
        await context.SaveChangesAsync(ct);
        return settings;
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken ct = default)
    {
        await using var context = await _contexts.CreateDbContextAsync(ct);
        var stored = await context.AppSettings.FirstOrDefaultAsync(s => s.UserId == settings.UserId, ct);
        if (stored is null)
            context.AppSettings.Add(settings);
        else
            stored.CopyFrom(settings);
        await context.SaveChangesAsync(ct);
    }
}
