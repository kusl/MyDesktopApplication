using System.Text;
using MyDesktopApplication.Core.Context;
using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Core.Interfaces;
using MyDesktopApplication.Shared.ViewModels;
using MyDesktopApplication.Shared.Views;
using NSubstitute;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.UI.Tests;

public class SettingsViewModelTests
{
    private readonly IDataExchangeService _json = Substitute.For<IDataExchangeService>();
    private readonly ISqliteBackupService _database = Substitute.For<ISqliteBackupService>();
    private readonly IHistoryResetService _reset = Substitute.For<IHistoryResetService>();
    private readonly IActionRecorder _recorder = Substitute.For<IActionRecorder>();
    private readonly IPermissionService _permissions = Substitute.For<IPermissionService>();
    private readonly IContextSnapshotProvider _contexts = Substitute.For<IContextSnapshotProvider>();
    private readonly SettingsViewModel _viewModel;

    public SettingsViewModelTests()
    {
        _contexts.GetReadiness().Returns(new ContextReadiness(
            CaptureStatus.NotAsked,
            CaptureStatus.Captured,
            7,
            new BatteryReading(CaptureStatus.Captured, 81, true),
            NetworkReading.Captured(NetworkKind.Wifi)));
        _viewModel = new SettingsViewModel(
            null,
            Fakes.Swipes(Fakes.Swipe("FRA", true)),
            Fakes.Matches(),
            _json,
            _database,
            _reset,
            _recorder,
            _contexts,
            _permissions,
            clock: new FixedClock(Fakes.Now));
    }

    [Theory]
    [InlineData(BackupFormat.Json, "countryquiz-data-2026-03-04-05-06-07.json")]
    [InlineData(BackupFormat.Sqlite, "countryquiz-data-2026-03-04-05-06-07.db")]
    public void SavePicker_GetsTheWholeNameAndNoSecondExtension(BackupFormat format, string expected)
    {
        var options = SettingsView.CreateSaveOptions(format, _viewModel.CreateExportName(format));

        options.SuggestedFileName.ShouldBe(expected);
        options.DefaultExtension.ShouldBeNull();
    }

    [Fact]
    public async Task Export_SavesPendingRecordsFirst()
    {
        _json.ExportAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult("{}"));

        var content = await _viewModel.BuildExportAsync(BackupFormat.Json);

        Encoding.UTF8.GetString(content).ShouldBe("{}");
        await _recorder.Received(1).FlushAsync();
    }

    [Fact]
    public async Task Import_WaitsForConfirmation_ThenReportsTheCounts()
    {
        ImportOutcome outcome = new ImportSummary(new MergeCount(2, 1), new MergeCount(3, 0), new MergeCount(0, 4));
        _json.ImportAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(outcome));
        var changes = 0;
        _viewModel.DataChanged += (_, _) => changes++;

        _viewModel.BeginImport("{}"u8.ToArray());
        _viewModel.IsImportConfirmationVisible.ShouldBeTrue();
        await _json.DidNotReceive().ImportAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _viewModel.ConfirmImportCommand.ExecuteAsync(null);

        _viewModel.IsImportConfirmationVisible.ShouldBeFalse();
        _viewModel.IsStatusError.ShouldBeFalse();
        _viewModel.StatusText.ShouldBe("Added 2 answers, 3 swipes and 0 matchups. 5 were already here.");
        changes.ShouldBe(1);
    }

    [Fact]
    public async Task Import_RecognizesADatabaseByItsContent()
    {
        ImportOutcome outcome = new ImportSummary(default, new MergeCount(1, 0), default);
        _database.ImportAsync(Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(outcome));

        _viewModel.BeginImport("SQLite format 3\0"u8.ToArray());
        await _viewModel.ConfirmImportCommand.ExecuteAsync(null);

        await _database.Received(1).ImportAsync(Arg.Any<string>(), Arg.Any<Stream>(), Arg.Any<CancellationToken>());
        await _json.DidNotReceive().ImportAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RejectedImport_ShowsTheReason()
    {
        ImportOutcome outcome = new ImportRejected("Not a backup.");
        _json.ImportAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(outcome));
        var changes = 0;
        _viewModel.DataChanged += (_, _) => changes++;

        _viewModel.BeginImport([1, 2, 3]);
        await _viewModel.ConfirmImportCommand.ExecuteAsync(null);

        _viewModel.IsStatusError.ShouldBeTrue();
        _viewModel.StatusText.ShouldBe("Not a backup.");
        changes.ShouldBe(0);
    }

    [Fact]
    public async Task CancelledImport_ImportsNothing()
    {
        _viewModel.BeginImport("{}"u8.ToArray());
        _viewModel.CancelImportCommand.Execute(null);

        await _viewModel.ConfirmImportCommand.ExecuteAsync(null);

        await _json.DidNotReceive().ImportAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Reset_AsksFirst_ThenDeletesTheHistory()
    {
        _reset.DeleteAllAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(6));
        var changes = 0;
        _viewModel.DataChanged += (_, _) => changes++;

        _viewModel.RequestResetCommand.Execute(null);
        _viewModel.IsResetConfirmationVisible.ShouldBeTrue();
        await _reset.DidNotReceive().DeleteAllAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
        await _viewModel.ConfirmResetCommand.ExecuteAsync(null);

        await _reset.Received(1).DeleteAllAsync("default", Arg.Any<CancellationToken>());
        _viewModel.IsResetConfirmationVisible.ShouldBeFalse();
        changes.ShouldBe(1);
    }

    [Fact]
    public void CancelledReset_DeletesNothing()
    {
        _viewModel.RequestResetCommand.Execute(null);
        _viewModel.CancelResetCommand.Execute(null);

        _viewModel.IsResetConfirmationVisible.ShouldBeFalse();
        _reset.DidNotReceive().DeleteAllAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Readiness_ShowsTheExactStatusOfEachSource()
    {
        await _viewModel.InitializeAsync();

        _viewModel.Readiness.Select(item => item.Label).ShouldBe(["Location", "Sensors", "Battery", "Network"]);
        _viewModel.Readiness.Select(item => item.Detail)
            .ShouldBe(["Not asked yet", "7 of 10 available", "81%, charging", "Wi-Fi"]);
        _viewModel.Readiness[0].NeedsAttention.ShouldBeTrue();
        _viewModel.SwipeCount.ShouldBe(1);
    }

    [Fact]
    public async Task Permissions_CanBeRequested_AndThenChangedInSystemSettings()
    {
        _permissions.IsSupported.Returns(true);
        _permissions.HasMissingPermissions.Returns(true);
        _viewModel.RefreshReadiness();
        _viewModel.CanRequestPermissions.ShouldBeTrue();
        _viewModel.CanOpenSystemSettings.ShouldBeFalse();

        await _viewModel.RequestPermissionsCommand.ExecuteAsync(null);

        await _permissions.Received(1).RequestAsync(Arg.Any<CancellationToken>());
        _viewModel.Preferences.PermissionsAsked.ShouldBeTrue();
        _viewModel.CanOpenSystemSettings.ShouldBeTrue();
    }

    [Fact]
    public void CanExchange_FalseWithoutServices()
    {
        new SettingsViewModel().CanExchange.ShouldBeFalse();
        _viewModel.CanExchange.ShouldBeTrue();
    }
}
