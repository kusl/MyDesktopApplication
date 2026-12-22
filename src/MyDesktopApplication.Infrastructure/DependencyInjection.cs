using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Identity;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Recording;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Repositories;
using MyDesktopApplication.Infrastructure.Services;

namespace MyDesktopApplication.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string? dbPath = null)
    {
        var path = dbPath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "CountryQuiz",
            "countryquiz.db");

        if (Path.GetDirectoryName(path) is { Length: > 0 } directory)
            Directory.CreateDirectory(directory);

        var connectionString = new SqliteConnectionStringBuilder { DataSource = path }.ToString();
        services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connectionString));

        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IMonotonicIdGenerator>(Uuid7Generator.Shared);

        services.AddSingleton<IGameStateRepository, GameStateRepository>();
        services.AddSingleton<IAppSettingsRepository, AppSettingsRepository>();
        services.AddSingleton<ISwipeVoteRepository, SwipeVoteRepository>();
        services.AddSingleton<IMatchVoteRepository, MatchVoteRepository>();
        services.AddSingleton<IQuizAnswerRepository, QuizAnswerRepository>();

        services.AddSingleton<IDataExchangeService, DataExchangeService>();
        services.AddSingleton<ISqliteBackupService, SqliteBackupService>();
        services.AddSingleton<IHistoryResetService, HistoryResetService>();

        services.AddSingleton<IContextSnapshotProvider, ContextSnapshotProvider>();
        services.AddSingleton<IActionRecorder, ActionRecorder>();

        return services;
    }

    public static void InitializeDatabase(this IServiceProvider services)
    {
        using var context = services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext();
        AppDbInitializer.Initialize(context);
    }
}
