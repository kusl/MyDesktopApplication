using MyDesktopApplication.Core.Exchange;

namespace MyDesktopApplication.Core.Interfaces;

public interface ISqliteBackupService
{
    Task ExportAsync(Stream destination, CancellationToken ct = default);
    Task<ImportOutcome> ImportAsync(string userId, Stream source, CancellationToken ct = default);
}
