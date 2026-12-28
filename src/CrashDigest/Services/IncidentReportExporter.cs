using System.IO;
using System.Text;
using Tesselware.CrashDigest.Models;

namespace Tesselware.CrashDigest.Services;

public static class IncidentReportExporter
{
    public static async Task ExportMarkdownAsync(
        Incident incident,
        string filePath,
        CancellationToken cancellationToken)
    {
        var content = new StringBuilder()
            .AppendLine("# CrashDigest incident report")
            .AppendLine()
            .AppendLine(string.Format("- Application: {0}", incident.ApplicationName))
            .AppendLine(string.Format("- Occurred: {0:yyyy-MM-dd HH:mm:ss zzz}", incident.OccurredAt.ToLocalTime()))
            .AppendLine(string.Format("- Severity: {0}", incident.SeverityLabel))
            .AppendLine(string.Format("- Event ID: {0}", incident.EventId))
            .AppendLine(string.Format("- Faulting module: {0}", incident.FaultingModule))
            .AppendLine(string.Format("- Error code: {0}", incident.ErrorCodeLabel))
            .AppendLine(string.Format("- Source: {0}", incident.Source))
            .AppendLine(string.Format("- Review state: {0}", incident.ReviewLabel))
            .AppendLine()
            .AppendLine("## User note")
            .AppendLine()
            .AppendLine(string.IsNullOrWhiteSpace(incident.UserNote) ? "No note." : incident.UserNote)
            .AppendLine()
            .AppendLine("## Evidence")
            .AppendLine()
            .AppendLine(incident.Evidence)
            .AppendLine()
            .AppendLine("> Generated locally by Tesselware CrashDigest 0.1.0.")
            .ToString();

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await File.WriteAllTextAsync(filePath, content, Encoding.UTF8, cancellationToken);
    }
}
