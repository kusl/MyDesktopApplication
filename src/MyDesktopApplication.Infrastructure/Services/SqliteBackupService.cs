using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Observability;

namespace MyDesktopApplication.Infrastructure.Services;

public sealed class SqliteBackupService : ISqliteBackupService
{
    private static readonly (string Table, string[] Columns)[] RequiredSchema =
    [
        ("GameStates", ["Id", "UserId", "CurrentScore", "HighScore", "BestStreak", "TotalCorrect", "TotalAnswered"]),
        ("SwipeVotes", ["Id", "UserId", "CountryCode", "Liked", "VotedAt"]),
        ("MatchVotes", ["Id", "UserId", "WinnerCode", "LoserCode", "VotedAt"])
    ];

    private readonly IDbContextFactory<AppDbContext> _contexts;
    private readonly IGameTelemetry? _telemetry;
    private readonly ILogger<SqliteBackupService> _logger;

    public SqliteBackupService(
        IDbContextFactory<AppDbContext> contexts,
        IGameTelemetry? telemetry = null,
        ILogger<SqliteBackupService>? logger = null)
    {
        _contexts = contexts;
        _telemetry = telemetry;
        _logger = logger ?? NullLogger<SqliteBackupService>.Instance;
    }

    public async Task ExportAsync(Stream destination, CancellationToken ct = default)
    {
        using var activity = AppTelemetry.ActivitySource.StartActivity("History.ExportSqlite");
        try
        {
            using var workspace = new TemporaryFolder();
            var snapshot = workspace.GetPath("export.db");
            await CreateSnapshotAsync(snapshot, ct);

            await using var source = File.OpenRead(snapshot);
            await source.CopyToAsync(destination, ct);
            await destination.FlushAsync(ct);

            activity?.SetTag("export.length", source.Length);
            _telemetry?.RecordExport(BackupFormat.Sqlite, succeeded: true);
        }
        catch (Exception ex)
        {
            _telemetry?.RecordExport(BackupFormat.Sqlite, succeeded: false);
            _logger.LogError(ex, "SQLite export failed");
            throw;
        }
    }

    public async Task<ImportOutcome> ImportAsync(string userId, Stream source, CancellationToken ct = default)
    {
        using var activity = AppTelemetry.ActivitySource.StartActivity("History.ImportSqlite");
        var outcome = await ImportCoreAsync(userId, source, ct);
        _telemetry?.RecordImport(BackupFormat.Sqlite, outcome);
        return outcome;
    }

    private async Task<ImportOutcome> ImportCoreAsync(string userId, Stream source, CancellationToken ct)
    {
        using var workspace = new TemporaryFolder();
        var copy = workspace.GetPath("import.db");
        await using (var file = File.Create(copy))
            await source.CopyToAsync(file, ct);

        HistoryBatch batch;
        try
        {
            if (FindProblem(copy) is { } problem)
                return new ImportRejected(problem);
            batch = await ReadAsync(copy, userId, ct);
        }
        catch (Exception ex) when (ex is SqliteException or FormatException or InvalidCastException
            or InvalidOperationException or ArgumentException)
        {
            _logger.LogWarning(ex, "Rejected a SQLite import");
            return new ImportRejected("This database is damaged and cannot be imported.");
        }

        await using var context = await _contexts.CreateDbContextAsync(ct);
        return await HistoryMerger.MergeAsync(context, userId, batch, ct);
    }

    private async Task CreateSnapshotAsync(string path, CancellationToken ct)
    {
        await using var context = await _contexts.CreateDbContextAsync(ct);
        await context.Database.OpenConnectionAsync(ct);
        await using var command = ((SqliteConnection)context.Database.GetDbConnection()).CreateCommand();
        command.CommandText = "VACUUM INTO $path";
        command.Parameters.AddWithValue("$path", path);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static string? FindProblem(string path)
    {
        if (!HasSqliteHeader(path))
            return "This file is not a SQLite database.";

        using var connection = new SqliteConnection(ConnectionString(path, SqliteOpenMode.ReadOnly));
        connection.Open();

        using (var check = connection.CreateCommand())
        {
            check.CommandText = "PRAGMA quick_check";
            if (check.ExecuteScalar() is not "ok")
                return "This database is damaged and cannot be imported.";
        }

        if (SchemaUpgrader.ReadVersion(connection) > SchemaUpgrader.CurrentVersion)
            return "This database was made by a newer version of Country Quiz. Update the app, then try again.";

        var matches = RequiredSchema.All(entry =>
            SqliteSchema.IsTable(connection, entry.Table)
            && entry.Columns.All(SqliteSchema.GetColumns(connection, entry.Table).Contains));
        return matches ? null : "This database is not a Country Quiz backup.";
    }

    private static bool HasSqliteHeader(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length < SqliteFileSignature.MinimumFileLength)
            return false;

        Span<byte> header = stackalloc byte[16];
        file.ReadExactly(header);
        return SqliteFileSignature.Matches(header);
    }

    private static async Task<HistoryBatch> ReadAsync(string path, string userId, CancellationToken ct)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(ConnectionString(path, SqliteOpenMode.ReadWrite))
            .Options;

        await using var context = new AppDbContext(options);
        AppDbInitializer.Initialize(context);

        return new HistoryBatch(
            await ReadEventsAsync<QuizAnswer>(context, userId, ct),
            await ReadEventsAsync<SwipeVote>(context, userId, ct),
            await ReadEventsAsync<MatchVote>(context, userId, ct),
            await context.GameStates.AsNoTracking().FirstOrDefaultAsync(g => g.UserId == userId, ct));
    }

    private static async Task<IReadOnlyList<TEvent>> ReadEventsAsync<TEvent>(
        AppDbContext context,
        string userId,
        CancellationToken ct) where TEvent : UserEvent
        => await context.Set<TEvent>().AsNoTracking().Where(e => e.UserId == userId).ToListAsync(ct);

    private static string ConnectionString(string path, SqliteOpenMode mode)
        => new SqliteConnectionStringBuilder { DataSource = path, Mode = mode, Pooling = false }.ToString();
}
