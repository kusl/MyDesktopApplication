namespace MyDesktopApplication.Core.Interfaces;

public readonly record struct DataImportResult(int SwipeVotes, int MatchVotes);

public interface IDataExchangeService
{
    Task<string> ExportAsync(string userId, CancellationToken ct = default);
    Task<DataImportResult> ImportAsync(string userId, string json, CancellationToken ct = default);
}
