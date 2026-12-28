using Tesselware.CrashDigest.Models;

namespace Tesselware.CrashDigest.Services;

public sealed class CompositeIncidentScanner : IIncidentScanner
{
    private readonly IIncidentScanner _eventLogScanner;
    private readonly IIncidentScanner _werScanner;

    public CompositeIncidentScanner(IIncidentScanner eventLogScanner, IIncidentScanner werScanner)
    {
        _eventLogScanner = eventLogScanner;
        _werScanner = werScanner;
    }

    public bool IncludeWer { get; set; } = true;

    public async Task<ScanResult> ScanAsync(
        DateTimeOffset since,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var eventResult = await _eventLogScanner.ScanAsync(
            since,
            new Progress<ScanProgress>(update =>
                progress?.Report(update with
                {
                    Percent = Math.Min(70, update.Percent * 70 / 100),
                    Source = "Application Event Log"
                })),
            cancellationToken);

        var results = new List<ScanResult> { eventResult };
        if (IncludeWer)
        {
            results.Add(await _werScanner.ScanAsync(
                since,
                new Progress<ScanProgress>(update =>
                    progress?.Report(update with
                    {
                        Percent = 70 + Math.Min(29, update.Percent * 29 / 100),
                        Source = "Windows Error Reporting"
                    })),
                cancellationToken));
        }

        var incidents = results
            .SelectMany(result => result.Incidents)
            .GroupBy(item => item.Id, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderByDescending(item => item.OccurredAt)
            .ToArray();
        var warnings = results.Where(result => !string.IsNullOrWhiteSpace(result.WarningMessage))
            .Select(result => result.WarningMessage!)
            .ToArray();
        var sourceBreakdown = results
            .SelectMany(result => result.SourceBreakdown ?? new Dictionary<string, int>())
            .GroupBy(pair => pair.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Sum(pair => pair.Value), StringComparer.Ordinal);

        progress?.Report(new ScanProgress(
            100,
            "Сканирование завершено",
            results.Sum(result => result.EventsRead),
            "Все источники"));

        return new ScanResult(
            incidents,
            DateTimeOffset.Now,
            results.Sum(result => result.EventsRead),
            warnings.Length,
            warnings.Length == 0 ? null : string.Join(" ", warnings),
            null,
            sourceBreakdown);
    }
}
