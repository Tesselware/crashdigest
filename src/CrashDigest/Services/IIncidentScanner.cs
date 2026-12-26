using Tesselware.CrashDigest.Models;

namespace Tesselware.CrashDigest.Services;

public interface IIncidentScanner
{
    Task<ScanResult> ScanAsync(
        DateTimeOffset since,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken);
}
