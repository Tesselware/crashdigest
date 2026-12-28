using System.IO;
using System.IO.Compression;

namespace Tesselware.CrashDigest.Services;

public sealed record BackupRestoreResult(string ArchivePath, string RollbackPath, int FilesRestored);

public sealed class LocalBackupService
{
    private readonly string _incidentPath;
    private readonly string _settingsPath;
    private readonly string _historyPath;

    public LocalBackupService(LocalIncidentStore incidents, LocalUserSettingsStore settings)
        : this(incidents.FilePath, settings.SettingsPath, settings.HistoryPath)
    {
    }

    public LocalBackupService(string incidentPath, string settingsPath, string historyPath)
    {
        _incidentPath = incidentPath;
        _settingsPath = settingsPath;
        _historyPath = historyPath;
    }

    public IReadOnlyList<string> SourceFiles => new[] { _incidentPath, _settingsPath, _historyPath };

    public async Task CreateBackupAsync(string archivePath, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(archivePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = File.Create(archivePath);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create);
        foreach (var source in SourceFiles.Where(File.Exists))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var entry = archive.CreateEntry(Path.GetFileName(source), CompressionLevel.Optimal);
            await using var entryStream = entry.Open();
            await using var sourceStream = File.OpenRead(source);
            await sourceStream.CopyToAsync(entryStream, cancellationToken);
        }
    }

    public async Task<BackupRestoreResult> RestoreAsync(string archivePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(archivePath))
        {
            throw new FileNotFoundException("Backup archive not found.", archivePath);
        }

        var rollbackPath = Path.Combine(
            Path.GetDirectoryName(_incidentPath)!,
            $"CrashDigest-rollback-{DateTime.Now:yyyyMMdd-HHmmss}.zip");
        await CreateBackupAsync(rollbackPath, cancellationToken);

        var restored = 0;
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var entry in archive.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (entry.FullName is not ("incidents.json" or "settings.json" or "scan-history.json"))
            {
                continue;
            }

            var destination = Path.Combine(Path.GetDirectoryName(_incidentPath)!, entry.FullName);
            var temporary = destination + ".restore.tmp";
            await using (var source = entry.Open())
            await using (var target = File.Create(temporary))
            {
                await source.CopyToAsync(target, cancellationToken);
            }

            File.Move(temporary, destination, true);
            restored++;
        }

        return new BackupRestoreResult(archivePath, rollbackPath, restored);
    }
}

