namespace Tesselware.CrashDigest.Models;

public sealed record ScanProgress(int Percent, string Message, int EventsRead, string Source = "");

public sealed record ScanResult(
    IReadOnlyList<Incident> Incidents,
    DateTimeOffset CompletedAt,
    int EventsRead,
    int Warnings,
    string? WarningMessage = null,
    string? ErrorMessage = null,
    IReadOnlyDictionary<string, int>? SourceBreakdown = null);

public sealed record ScanHistoryEntry(
    DateTimeOffset CompletedAt,
    int IncidentCount,
    int EventsRead,
    int WarningCount,
    string Scope,
    string Status);

public sealed record ScanProfile(
    string Name,
    int PeriodDays,
    bool IncludeWer,
    bool KeepHistory);

public sealed record UserSettings(
    string SelectedProfile = "Неделя",
    int PeriodDays = 7,
    bool IncludeWer = true,
    bool KeepHistory = true,
    bool IsDarkTheme = false,
    bool HotkeysEnabled = true);
