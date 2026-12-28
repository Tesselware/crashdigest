using System.IO;
using System.Text.Json;
using Tesselware.CrashDigest.Models;

namespace Tesselware.CrashDigest.Services;

public interface IUserSettingsStore
{
    Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken);
    Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken);
    Task<IReadOnlyList<ScanHistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken);
    Task AppendHistoryAsync(ScanHistoryEntry entry, CancellationToken cancellationToken);
}

public sealed class LocalUserSettingsStore : IUserSettingsStore
{
    private readonly string _directory;
    private readonly string _settingsPath;
    private readonly string _historyPath;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public LocalUserSettingsStore()
    {
        _directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware",
            "CrashDigest");
        _settingsPath = Path.Combine(_directory, "settings.json");
        _historyPath = Path.Combine(_directory, "scan-history.json");
    }

    public string SettingsPath => _settingsPath;
    public string HistoryPath => _historyPath;

    public async Task<UserSettings> LoadSettingsAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(_settingsPath))
            {
                return new UserSettings();
            }

            await using var stream = File.OpenRead(_settingsPath);
            return await JsonSerializer.DeserializeAsync<UserSettings>(stream, JsonOptions, cancellationToken)
                ?? new UserSettings();
        }
        catch (IOException)
        {
            return new UserSettings();
        }
        catch (JsonException)
        {
            return new UserSettings();
        }
    }

    public async Task SaveSettingsAsync(UserSettings settings, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_directory);
        await using var stream = File.Create(_settingsPath);
        await JsonSerializer.SerializeAsync(stream, settings, JsonOptions, cancellationToken);
    }

    public async Task<IReadOnlyList<ScanHistoryEntry>> LoadHistoryAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(_historyPath))
            {
                return Array.Empty<ScanHistoryEntry>();
            }

            await using var stream = File.OpenRead(_historyPath);
            return await JsonSerializer.DeserializeAsync<List<ScanHistoryEntry>>(stream, JsonOptions, cancellationToken)
                ?? new List<ScanHistoryEntry>();
        }
        catch (IOException)
        {
            return Array.Empty<ScanHistoryEntry>();
        }
        catch (JsonException)
        {
            return Array.Empty<ScanHistoryEntry>();
        }
    }

    public async Task AppendHistoryAsync(ScanHistoryEntry entry, CancellationToken cancellationToken)
    {
        var history = (await LoadHistoryAsync(cancellationToken)).Prepend(entry).Take(50).ToArray();
        Directory.CreateDirectory(_directory);
        await using var stream = File.Create(_historyPath);
        await JsonSerializer.SerializeAsync(stream, history, JsonOptions, cancellationToken);
    }
}


