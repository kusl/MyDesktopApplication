namespace MyDesktopApplication.Core.Interfaces;

public interface IPermissionService
{
    bool IsSupported { get; }
    bool HasMissingPermissions { get; }
    Task RequestAsync(CancellationToken ct = default);
    void OpenSystemSettings();
}
