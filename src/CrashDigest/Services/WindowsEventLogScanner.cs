using System.IO;
using System.Diagnostics.Eventing.Reader;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Tesselware.CrashDigest.Models;

namespace Tesselware.CrashDigest.Services;

/// <summary>
/// Read-only collector for Windows Application Error and Windows Error Reporting events.
/// It never changes event logs, services, processes, or system configuration.
/// </summary>
public sealed class WindowsEventLogScanner : IIncidentScanner
{
    private static readonly Regex ApplicationNameRegex = new(
        @"(?:Faulting application name|Имя сбойного приложения):\s*([^,\r\n]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex ModuleNameRegex = new(
        @"(?:Faulting module name|Имя сбойного модуля):\s*([^,\r\n]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex ExceptionRegex = new(
        @"(?:Exception code|Код исключения):\s*(0x[0-9a-f]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public Task<ScanResult> ScanAsync(
        DateTimeOffset since,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        return Task.Run(() => Scan(since, progress, cancellationToken), cancellationToken);
    }

    private static ScanResult Scan(
        DateTimeOffset since,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        var incidents = new List<Incident>();
        var warnings = new List<string>();
        var eventsRead = 0;
        var query = $"*[System[(EventID=1000 or EventID=1001) and TimeCreated[timediff(@SystemTime) <= {(DateTimeOffset.UtcNow - since.ToUniversalTime()).TotalMilliseconds:0}]]]";

        try
        {
            var logQuery = new EventLogQuery("Application", PathType.LogName, query)
            {
                ReverseDirection = true
            };

            using var reader = new EventLogReader(logQuery);
            for (EventRecord? record = reader.ReadEvent(); record is not null; record = reader.ReadEvent())
            {
                cancellationToken.ThrowIfCancellationRequested();
                eventsRead++;
                var incident = ConvertRecord(record);
                if (incident is not null)
                {
                    incidents.Add(incident);
                }

                if (eventsRead % 10 == 0)
                {
                    progress?.Report(new ScanProgress(
                        Math.Min(95, 10 + eventsRead / 4),
                        $"Обработано событий: {eventsRead}",
                        eventsRead));
                }

                record.Dispose();
            }
        }
        catch (UnauthorizedAccessException)
        {
            warnings.Add("Windows не разрешила чтение журнала Application. Запустите сканирование из обычной учётной записи или проверьте политики доступа.");
        }
        catch (EventLogNotFoundException)
        {
            warnings.Add("Журнал Application недоступен на этом компьютере.");
        }
        catch (EventLogException exception)
        {
            warnings.Add($"Журнал Windows вернул ошибку: {exception.Message}");
        }

        var deduplicated = incidents
            .GroupBy(item => item.Id, StringComparer.Ordinal)
            .Select(group => group.First())
            .OrderByDescending(item => item.OccurredAt)
            .ToArray();

        progress?.Report(new ScanProgress(100, "Сканирование завершено", eventsRead));
        return new ScanResult(
            deduplicated,
            DateTimeOffset.Now,
            eventsRead,
            warnings.Count,
            warnings.Count == 0 ? null : string.Join(" ", warnings),
            null,
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["Application Event Log"] = eventsRead
            });
    }

    private static Incident? ConvertRecord(EventRecord record)
    {
        var occurredAt = record.TimeCreated.HasValue
            ? new DateTimeOffset(record.TimeCreated.Value)
            : DateTimeOffset.Now;
        var eventId = record.Id.ToString();
        var description = SafeDescription(record);
        var application = ReadValue(ApplicationNameRegex, description) ?? "Неизвестное приложение";
        var module = ReadValue(ModuleNameRegex, description) ?? record.ProviderName ?? "Неизвестный модуль";
        var errorCode = ReadValue(ExceptionRegex, description);
        var processName = Path.GetFileNameWithoutExtension(application.Trim()) is { Length: > 0 } process
            ? process
            : application;
        var severity = eventId == "1000" ? IncidentSeverity.Critical : IncidentSeverity.Warning;
        var summary = eventId == "1000"
            ? $"Приложение завершилось с ошибкой в модуле {module}."
            : "Windows зарегистрировала отчёт об ошибке приложения.";
        var evidence = LimitEvidence(description);

        return new Incident(
            CreateId(occurredAt, application, eventId, module),
            occurredAt,
            application.Trim(),
            processName.Trim(),
            eventId,
            module.Trim(),
            severity,
            summary,
            record.ProviderName ?? "Application",
            errorCode,
            evidence);
    }

    private static string SafeDescription(EventRecord record)
    {
        try
        {
            return record.FormatDescription() ?? string.Empty;
        }
        catch (EventLogException)
        {
            return record.ProviderName ?? string.Empty;
        }
    }

    private static string? ReadValue(Regex regex, string value)
    {
        var match = regex.Match(value);
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static string LimitEvidence(string value)
    {
        var compact = value.Replace("\r", " ").Replace("\n", " ").Trim();
        return compact.Length <= 600 ? compact : compact[..600] + "…";
    }

    private static string CreateId(DateTimeOffset occurredAt, string application, string eventId, string module)
    {
        var raw = $"{occurredAt.UtcDateTime:O}|{application}|{eventId}|{module}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash)[..16];
    }
}



