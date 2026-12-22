using MyDesktopApplication.Core.Context;

namespace MyDesktopApplication.Core.Interfaces;

public interface IContextSnapshotProvider
{
    void Prefetch();
    ContextReadiness GetReadiness();
    Task<ContextSnapshot> CaptureAsync(CancellationToken ct = default);
}
