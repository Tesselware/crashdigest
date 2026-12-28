using System.IO;
using System.Security.Cryptography;
using System.Text;
using Tesselware.CrashDigest.Models;

namespace Tesselware.CrashDigest.Services;

/// <summary>
/// Reads local Windows Error Reporting .wer files without changing them.
/// </summary>
public sealed class WerReportScanner : IIncidentScanner
{
    private readonly IReadOnlyList<string> _roots;

    public WerReportScanner(IEnumerable<string>? roots = null)
    {
        _roots = (roots ?? DefaultRoots()).Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public Task<ScanResult> ScanAsync(
        DateTimeOffset since,
        IProgress<ScanProgress>? progress,
        CancellationToken cancellationToken)
    {
        return Task.Run(() => Scan(since, progress, cancellationToken), cancellationToken);
    }

    private ScanResult Scan(DateTimeOffset since, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        var incidents = new List<Incident>();
        var warnings = new List<string>();
        var filesRead = 0;
        var candidates = new List<string>();

        foreach (var root in _roots)
        {
            try
            {
                candidates.AddRange(Directory.EnumerateFiles(root, "Report.wer", SearchOption.AllDirectories).Take(500));
            }
            catch (UnauthorizedAccessException)
            {
                warnings.Add($"WER каталог недоступен: {root}");
            }
            catch (IOException exception)
            {
                warnings.Add($"Не удалось перечислить WER каталог {root}: {exception.Message}");
            }
        }

        foreach (var file in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var report = ParseReport(file);
                var occurredAt = report.TryGetValue("ReportTime", out var reportTime)
                    && DateTimeOffset.TryParse(reportTime, out var parsed)
                    ? parsed
                    : new DateTimeOffset(File.GetLastWriteTimeUtc(file));
                if (occurredAt < since)
                {
                    continue;
                }

                incidents.Add(ToIncident(file, report, occurredAt));
                filesRead++;
                if (filesRead % 10 == 0)
                {
                    progress?.Report(new ScanProgress(
                        Math.Min(95, 10 + filesRead / 4),
                        $"WER reports: {filesRead}",
                        filesRead,
                        "Windows Error Reporting"));
                }
            }
            catch (UnauthorizedAccessException)
            {
                warnings.Add($"Нет доступа к WER report: {Path.GetFileName(Path.GetDirectoryName(file))}");
            }
            catch (IOException exception)
            {
                warnings.Add($"Не удалось прочитать WER report: {exception.Message}");
            }
        }

        return new ScanResult(
            incidents.OrderByDescending(item => item.OccurredAt).ToArray(),
            DateTimeOffset.Now,
            filesRead,
            warnings.Count,
            warnings.Count == 0 ? null : string.Join(" ", warnings),
            null,
            new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["Windows Error Reporting"] = filesRead
            });
    }

    private static Dictionary<string, string> ParseReport(string file)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in File.ReadLines(file))
        {
            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var key = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();
            result[key] = value;
        }

        return result;
    }

    private static Incident ToIncident(string file, IReadOnlyDictionary<string, string> report, DateTimeOffset occurredAt)
    {
        report.TryGetValue("AppName", out var appName);
        report.TryGetValue("ApplicationName", out var applicationName);
        report.TryGetValue("AppPath", out var appPath);
        report.TryGetValue("FaultingApplicationPath", out var faultingPath);
        report.TryGetValue("FaultingModuleName", out var module);
        report.TryGetValue("ExceptionCode", out var exceptionCode);
        report.TryGetValue("EventType", out var eventType);
        report.TryGetValue("ReportId", out var reportId);
        report.TryGetValue("FriendlyEventName", out var friendlyName);

        var application = FirstNonEmpty(appName, applicationName, Path.GetFileName(appPath), Path.GetFileName(faultingPath), "Неизвестное приложение");
        var faultingModule = FirstNonEmpty(module, "Неизвестный модуль");
        var severity = (eventType ?? string.Empty).Contains("APPCRASH", StringComparison.OrdinalIgnoreCase)
            ? IncidentSeverity.Critical
            : IncidentSeverity.Warning;
        var summary = string.IsNullOrWhiteSpace(friendlyName)
            ? $"Windows Error Reporting зарегистрировала сбой {application}."
            : friendlyName;
        var evidence = LimitEvidence(string.Join(
            " ",
            new[]
            {
                $"Report: {Path.GetFileName(file)}",
                $"Application: {application}",
                $"Module: {faultingModule}",
                $"Exception: {exceptionCode}",
                $"ReportId: {reportId}",
                $"EventType: {eventType}"
            }.Where(value => !value.EndsWith(": ", StringComparison.Ordinal))));

        return new Incident(
            CreateId(occurredAt, application, reportId ?? string.Empty, faultingModule),
            occurredAt,
            application,
            Path.GetFileNameWithoutExtension(application),
            "WER",
            faultingModule,
            severity,
            summary,
            "Windows Error Reporting",
            exceptionCode,
            evidence);
    }

    private static IEnumerable<string> DefaultRoots()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var common = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        return new[]
        {
            Path.Combine(local, "Microsoft", "Windows", "WER", "ReportArchive"),
            Path.Combine(local, "Microsoft", "Windows", "WER", "ReportQueue"),
            Path.Combine(common, "Microsoft", "Windows", "WER", "ReportArchive"),
            Path.Combine(common, "Microsoft", "Windows", "WER", "ReportQueue")
        };
    }

    private static string FirstNonEmpty(params string?[] values) =>
        values.FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))?.Trim() ?? "Неизвестно";

    private static string LimitEvidence(string value) =>
        value.Length <= 600 ? value : value[..600] + "…";

    private static string CreateId(DateTimeOffset occurredAt, string application, string reportId, string module)
    {
        var raw = $"{occurredAt.UtcDateTime:O}|{application}|{reportId}|{module}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        return Convert.ToHexString(hash)[..16];
    }
}


