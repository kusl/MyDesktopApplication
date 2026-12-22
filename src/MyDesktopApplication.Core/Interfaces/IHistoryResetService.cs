namespace MyDesktopApplication.Core.Interfaces;

public interface IHistoryResetService
{
    Task<int> DeleteAllAsync(string userId, CancellationToken ct = default);
}
