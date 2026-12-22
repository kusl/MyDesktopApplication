using MyDesktopApplication.Core.Entities;

namespace MyDesktopApplication.Core.Interfaces;

public interface IAppSettingsRepository
{
    Task<AppSettings> GetOrCreateAsync(string userId, CancellationToken ct = default);
    Task SaveAsync(AppSettings settings, CancellationToken ct = default);
}
