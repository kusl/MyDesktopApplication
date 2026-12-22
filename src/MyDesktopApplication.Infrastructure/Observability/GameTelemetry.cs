using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Entities;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Core.Interfaces;

namespace MyDesktopApplication.Infrastructure.Observability;

public sealed class GameTelemetry : IGameTelemetry
{
    private readonly ILogger<GameTelemetry> _logger;
    private readonly Counter<long> _questions;
    private readonly Counter<long> _answers;
    private readonly Counter<long> _resets;
    private readonly Counter<long> _deletions;
    private readonly Counter<long> _swipes;
    private readonly Counter<long> _matches;
    private readonly Counter<long> _contextGroups;
    private readonly Histogram<double> _contextDuration;
    private readonly Counter<long> _exports;
    private readonly Counter<long> _imports;
    private readonly Counter<long> _importedRecords;
    private readonly Counter<long> _settingChanges;
    private readonly Counter<long> _saveFailures;

    public GameTelemetry(ILogger<GameTelemetry>? logger = null)
    {
        _logger = logger ?? NullLogger<GameTelemetry>.Instance;
        var meter = AppTelemetry.Meter;

        _questions = meter.CreateCounter<long>("countryquiz.questions_generated", "{question}", "Quiz questions generated.");
        _answers = meter.CreateCounter<long>("countryquiz.answers_submitted", "{answer}", "Answers submitted.");
        _resets = meter.CreateCounter<long>("countryquiz.games_reset", "{reset}", "Quiz games reset.");
        _deletions = meter.CreateCounter<long>("countryquiz.history_deleted", "{record}", "History records deleted by a full reset.");
        _swipes = meter.CreateCounter<long>("countryquiz.swipes_recorded", "{swipe}", "Swipe votes recorded.");
        _matches = meter.CreateCounter<long>("countryquiz.matches_recorded", "{match}", "Head-to-head matchups recorded.");
        _contextGroups = meter.CreateCounter<long>("countryquiz.context_groups", "{group}", "Context groups by capture status.");
        _contextDuration = meter.CreateHistogram<double>("countryquiz.context_duration", "ms", "Time taken to capture one context snapshot.");
        _exports = meter.CreateCounter<long>("countryquiz.exports", "{export}", "Backup exports.");
        _imports = meter.CreateCounter<long>("countryquiz.imports", "{import}", "Backup imports.");
        _importedRecords = meter.CreateCounter<long>("countryquiz.imported_records", "{record}", "Records read from backups.");
        _settingChanges = meter.CreateCounter<long>("countryquiz.setting_changes", "{change}", "Settings changed.");
        _saveFailures = meter.CreateCounter<long>("countryquiz.save_failures", "{failure}", "Records that could not be saved.");
    }

    public void RecordQuestionGenerated(QuestionType questionType)
        => _questions.Add(1, Tag("question_type", questionType.ToString()));

    public void RecordAnswer(bool isCorrect, QuestionType questionType)
        => _answers.Add(1, Tag("correct", isCorrect), Tag("question_type", questionType.ToString()));

    public void RecordGameReset() => _resets.Add(1);

    public void RecordHistoryDeleted(int records)
    {
        _deletions.Add(records);
        _logger.LogInformation("Deleted {Count} history records", records);
    }

    public void RecordSwipe(bool liked) => _swipes.Add(1, Tag("liked", liked));

    public void RecordMatch() => _matches.Add(1);

    public void RecordContextCaptured(ContextSnapshot snapshot, TimeSpan elapsed)
    {
        _contextDuration.Record(elapsed.TotalMilliseconds);
        RecordGroup("location", snapshot.Location.Status);
        RecordGroup("battery", snapshot.Battery.Status);
        RecordGroup("network", snapshot.Network.Status);
        foreach (var sensor in snapshot.Sensors)
            RecordGroup($"sensor.{sensor.Kind?.ToString() ?? "unknown"}", sensor.Status);
        _logger.LogDebug("Captured {Count} context readings", snapshot.CapturedCount);
    }

    public void RecordExport(BackupFormat format, bool succeeded)
    {
        _exports.Add(1, Tag("format", format.ToString()), Tag("succeeded", succeeded));
        _logger.LogInformation("Export as {Format} finished, succeeded: {Succeeded}", format, succeeded);
    }

    public void RecordImport(BackupFormat format, ImportOutcome outcome)
    {
        var succeeded = outcome switch
        {
            ImportSummary summary => RecordMerged(format, summary.Total),
            ImportRejected rejected => RecordRejected(format, rejected.Reason)
        };
        _imports.Add(1, Tag("format", format.ToString()), Tag("succeeded", succeeded));
    }

    public void RecordSettingChanged(string name, bool value)
    {
        _settingChanges.Add(1, Tag("setting", name), Tag("value", value));
        _logger.LogInformation("Setting {Setting} is now {Value}", name, value);
    }

    public void RecordSaveFailed(string recordType)
    {
        _saveFailures.Add(1, Tag("record_type", recordType));
        _logger.LogError("Could not save a {RecordType}", recordType);
    }

    private bool RecordMerged(BackupFormat format, MergeCount total)
    {
        _importedRecords.Add(total.Added, Tag("result", "added"));
        _importedRecords.Add(total.Skipped, Tag("result", "skipped"));
        _logger.LogInformation("Import from {Format} added {Added} and skipped {Skipped}", format, total.Added, total.Skipped);
        return true;
    }

    private bool RecordRejected(BackupFormat format, string reason)
    {
        _logger.LogWarning("Import from {Format} was rejected: {Reason}", format, reason);
        return false;
    }

    private void RecordGroup(string group, CaptureStatus status)
        => _contextGroups.Add(1, Tag("group", group), Tag("status", status.ToString()));

    private static KeyValuePair<string, object?> Tag(string key, object? value) => new(key, value);
}
