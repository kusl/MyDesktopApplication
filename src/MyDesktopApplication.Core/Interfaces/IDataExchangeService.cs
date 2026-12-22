using MyDesktopApplication.Core.Exchange;

namespace MyDesktopApplication.Core.Interfaces;

public interface IDataExchangeService
{
    Task<string> ExportAsync(string userId, CancellationToken ct = default);
    Task<ImportOutcome> ImportAsync(string userId, string json, CancellationToken ct = default);
}
