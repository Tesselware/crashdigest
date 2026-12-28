namespace Tesselware.CrashDigest.Models;

public enum IncidentSeverity
{
    Info,
    Warning,
    Critical
}

public sealed record Incident(
    string Id,
    DateTimeOffset OccurredAt,
    string ApplicationName,
    string ProcessName,
    string EventId,
    string FaultingModule,
    IncidentSeverity Severity,
    string Summary,
    string Source,
    string? ErrorCode,
    string Evidence,
    bool IsReviewed = false,
    string UserNote = "")
{
    public string SeverityLabel => Severity switch
    {
        IncidentSeverity.Critical => "Критичный",
        IncidentSeverity.Warning => "Внимание",
        _ => "Информация"
    };

    public string SeverityGlyph => Severity switch
    {
        IncidentSeverity.Critical => "!",
        IncidentSeverity.Warning => "△",
        _ => "i"
    };

    public string OccurredAtLabel => OccurredAt.ToLocalTime().ToString("dd MMM yyyy, HH:mm");

    public string ErrorCodeLabel => string.IsNullOrWhiteSpace(ErrorCode) ? "Код не указан" : ErrorCode;

    public string ReviewLabel => IsReviewed ? "Проверено" : "Требует проверки";
}
