using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Core.Identity;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Core.Serialization;
using MyDesktopApplication.Infrastructure.Data;
using MyDesktopApplication.Infrastructure.Observability;

namespace MyDesktopApplication.Infrastructure.Services;

public sealed class DataExchangeService : IDataExchangeService
{
    private readonly IDbContextFactory<AppDbContext> _contexts;
    private readonly TimeProvider _clock;
    private readonly IMonotonicIdGenerator _ids;
    private readonly IGameTelemetry? _telemetry;
    private readonly ILogger<DataExchangeService> _logger;

    public DataExchangeService(
        IDbContextFactory<AppDbContext> contexts,
        TimeProvider? clock = null,
        IMonotonicIdGenerator? ids = null,
        IGameTelemetry? telemetry = null,
        ILogger<DataExchangeService>? logger = null)
    {
        _contexts = contexts;
        _clock = clock ?? TimeProvider.System;
        _ids = ids ?? Uuid7Generator.Shared;
        _telemetry = telemetry;
        _logger = logger ?? NullLogger<DataExchangeService>.Instance;
    }

    public async Task<string> ExportAsync(string userId, CancellationToken ct = default)
    {
        using var activity = AppTelemetry.ActivitySource.StartActivity("History.ExportJson");
        try
        {
            var document = await BuildAsync(userId, ct);
            var json = JsonSerializer.Serialize(document, HistoryJson.Indented);
            activity?.SetTag("export.length", json.Length);
            _telemetry?.RecordExport(BackupFormat.Json, succeeded: true);
            return json;
        }
        catch (Exception ex)
        {
            _telemetry?.RecordExport(BackupFormat.Json, succeeded: false);
            _logger.LogError(ex, "JSON export failed");
            throw;
        }
    }

    public async Task<ImportOutcome> ImportAsync(string userId, string json, CancellationToken ct = default)
    {
        using var activity = AppTelemetry.ActivitySource.StartActivity("History.ImportJson");
        var outcome = await ImportCoreAsync(userId, json, ct);
        _telemetry?.RecordImport(BackupFormat.Json, outcome);
        return outcome;
    }

    private async Task<ImportOutcome> ImportCoreAsync(string userId, string json, CancellationToken ct)
    {
        HistoryBatch batch;
        try
        {
            var document = JsonSerializer.Deserialize<ExportDocument>(json, HistoryJson.Compact);
            if (document is null || ExportDocumentMapper.GetVersion(document) < 1)
                return new ImportRejected("This file is not a Country Quiz export.");
            if (ExportDocumentMapper.GetVersion(document) > ExportDocumentMapper.CurrentVersion)
                return new ImportRejected("This file was made by a newer version of Country Quiz. Update the app, then try again.");
            batch = ExportDocumentMapper.ToBatch(document);
        }
        catch (Exception ex) when (HistoryJson.IsFormatError(ex))
        {
            _logger.LogWarning(ex, "Rejected a JSON import");
            return new ImportRejected("This file is damaged or is not a Country Quiz export.");
        }

        await using var context = await _contexts.CreateDbContextAsync(ct);
        return await HistoryMerger.MergeAsync(context, userId, batch, ct);
    }

    private async Task<ExportDocument> BuildAsync(string userId, CancellationToken ct)
    {
        await using var context = await _contexts.CreateDbContextAsync(ct);
        var now = _clock.GetUtcNow();
        var settings = await context.AppSettings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
        var state = await context.GameStates.AsNoTracking().FirstOrDefaultAsync(g => g.UserId == userId, ct);
        var answers = await context.QuizAnswers.AsNoTracking()
            .Where(a => a.UserId == userId).OrderBy(a => a.AnsweredAt).ThenBy(a => a.Id).ToListAsync(ct);
        var swipes = await context.SwipeVotes.AsNoTracking()
            .Where(v => v.UserId == userId).OrderBy(v => v.VotedAt).ThenBy(v => v.Id).ToListAsync(ct);
        var matches = await context.MatchVotes.AsNoTracking()
            .Where(v => v.UserId == userId).OrderBy(v => v.VotedAt).ThenBy(v => v.Id).ToListAsync(ct);

        return new ExportDocument
        {
            FormatVersion = ExportDocumentMapper.CurrentVersion,
            ExportId = _ids.Next(now),
            ExportedAt = now,
            AppVersion = AppTelemetry.ProductVersion,
            UserId = userId,
            Settings = ExportDocumentMapper.ToRecord(settings ?? new AppSettings { UserId = userId }),
            GameState = ExportDocumentMapper.ToRecord(state ?? new GameState { UserId = userId }),
            QuizAnswers = [.. answers.Select(ExportDocumentMapper.ToRecord)],
            SwipeVotes = [.. swipes.Select(ExportDocumentMapper.ToRecord)],
            MatchVotes = [.. matches.Select(ExportDocumentMapper.ToRecord)]
        };
    }
}
