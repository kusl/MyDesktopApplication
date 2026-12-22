using MyDesktopApplication.Core.Exchange;
using MyDesktopApplication.Infrastructure.Repositories;
using MyDesktopApplication.Infrastructure.Services;
using Shouldly;
using Xunit;

namespace MyDesktopApplication.Integration.Tests;

public sealed class SqliteBackupServiceTests : IDisposable
{
    private readonly TestDatabase _source = new();
    private readonly TestDatabase _destination = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _source.Dispose();
        _destination.Dispose();
    }

    [Fact]
    public async Task Export_IsAValidDatabase()
    {
        await SampleHistory.AddAsync(_source, Ct);

        var content = await ExportAsync(_source);

        SqliteFileSignature.Matches(content).ShouldBeTrue();
        using var copy = new TestDatabase(initialize: false);
        await File.WriteAllBytesAsync(copy.FilePath, content, Ct);
        copy.ReadColumn("PRAGMA integrity_check").ShouldBe(["ok"]);
    }

    [Fact]
    public async Task ExportThenImport_KeepsEveryRecord()
    {
        await SampleHistory.AddAsync(_source, Ct);

        var summary = (await ImportAsync(_destination, await ExportAsync(_source))).ShouldBeImported();

        summary.Total.Added.ShouldBe(6);
        var votes = await new SwipeVoteRepository(_destination).GetForUserAsync("default", Ct);
        votes[0].Context!.Battery.Percent.ShouldBe(81);
        var state = await new GameStateRepository(_destination).GetOrCreateAsync("default", Ct);
        state.TotalAnswered.ShouldBe(3);
        state.HighScore.ShouldBe(2);
    }

    [Fact]
    public async Task Import_Twice_AddsNothingTheSecondTime()
    {
        await SampleHistory.AddAsync(_source, Ct);
        var content = await ExportAsync(_source);
        await ImportAsync(_destination, content);

        var second = (await ImportAsync(_destination, content)).ShouldBeImported();

        second.Total.ShouldBe(new MergeCount(0, 6));
    }

    [Fact]
    public async Task Import_MergesWithExistingRecords()
    {
        await SampleHistory.AddAsync(_source, Ct);
        await SampleHistory.AddAsync(_destination, Ct);

        await ImportAsync(_destination, await ExportAsync(_source));

        (await new SwipeVoteRepository(_destination).CountAsync("default", Ct)).ShouldBe(4);
        var state = await new GameStateRepository(_destination).GetOrCreateAsync("default", Ct);
        state.TotalAnswered.ShouldBe(6);
        state.TotalCorrect.ShouldBe(4);
    }

    [Fact]
    public async Task DatabaseFromTheFirstVersion_IsUpgradedAndMerged()
    {
        byte[] content;
        using (var old = FirstVersionDatabase.Create())
            content = await File.ReadAllBytesAsync(old.FilePath, Ct);

        var first = (await ImportAsync(_destination, content)).ShouldBeImported();
        var second = (await ImportAsync(_destination, content)).ShouldBeImported();

        first.Total.Added.ShouldBe(3);
        second.Total.Added.ShouldBe(0);
        var state = await new GameStateRepository(_destination).GetOrCreateAsync("default", Ct);
        state.TotalAnswered.ShouldBe(40);
        state.HighScore.ShouldBe(8);
    }

    [Fact]
    public async Task OtherFiles_AreRejected()
    {
        (await ImportAsync(_destination, [])).ShouldBeRejected();
        (await ImportAsync(_destination, new byte[4096])).ShouldBeRejected();
        (await ImportAsync(_destination, "SQLite format 3\0 and then nothing useful"u8.ToArray())).ShouldBeRejected();
    }

    [Fact]
    public async Task OtherDatabases_AreRejected()
    {
        using var other = new TestDatabase(initialize: false);
        other.Execute("CREATE TABLE Notes (Id INTEGER PRIMARY KEY, Text TEXT)");

        var outcome = await ImportAsync(_destination, await File.ReadAllBytesAsync(other.FilePath, Ct));

        outcome.ShouldBeRejected().Reason.ShouldContain("Country Quiz");
    }

    [Fact]
    public async Task DamagedDatabase_IsRejectedWithoutChangingAnything()
    {
        await SampleHistory.AddAsync(_source, Ct);
        await SampleHistory.AddAsync(_destination, Ct);
        var content = await ExportAsync(_source);
        content.AsSpan(4096).Fill(0xA5);

        (await ImportAsync(_destination, content)).ShouldBeRejected();

        (await new SwipeVoteRepository(_destination).CountAsync("default", Ct)).ShouldBe(2);
    }

    [Fact]
    public async Task DatabaseFromANewerVersion_IsRejected()
    {
        _source.Execute("PRAGMA user_version = 99");

        var outcome = await ImportAsync(_destination, await ExportAsync(_source));

        outcome.ShouldBeRejected().Reason.ShouldContain("newer version");
    }

    private static async Task<byte[]> ExportAsync(TestDatabase database)
    {
        using var buffer = new MemoryStream();
        await new SqliteBackupService(database).ExportAsync(buffer, Ct);
        return buffer.ToArray();
    }

    private static async Task<ImportOutcome> ImportAsync(TestDatabase database, byte[] content)
    {
        using var source = new MemoryStream(content);
        return await new SqliteBackupService(database).ImportAsync("default", source, Ct);
    }
}
