namespace Tesselware.CrashDigest.Models;

public sealed record ScanProgress(int Percent, string Message, int EventsRead);

public sealed record ScanResult(
    IReadOnlyList<Incident> Incidents,
    DateTimeOffset CompletedAt,
    int EventsRead,
    int Warnings,
    string? WarningMessage = null,
    string? ErrorMessage = null);
